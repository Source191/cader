## Context

See proposal.md, Why. `TableBody.Redraw` hands the selected row to `DetailReader.AskFor` after every input, and a load's result asks again (`refreshed`) when it left the selection where it was. `DetailReader.Reading` started a read on a pool thread for every new key and every refresh, numbered by `DetailRequests` so that only the newest answer for the selected row is shown; nothing limited how many ran. `DetailLoader.WorktreeAsync` awaited the origin record, the merge state, then the commits or changed files, one after another. Since `parallel-scan-reads` the scan and the sessions enrichment each make a `ReadSlots` of eight slots for their own git reads and dispose it when they end; since `show-refresh-progress` a scan's partial rows are applied while the table is unloaded, each one a redraw.

## Decisions

### 1. The rules in `DetailRequests`, the timer in `DetailReader`

`DetailRequests` stays the pure, UI-thread-only home of the pane's order, and answers each event with a `DetailStep`: `Start` a read of this request now, `Rest` (wait `RestBeforeReading`, 150 ms, then hand this ticket back to `Rested`) or `Wait` (nothing to start). `Moved` answers `Rest` with a new ticket, so a newer move makes an older ticket read nothing; `Ask`, for a refresh, a tab shown again or the first row after none, answers at once and voids a rest still waiting. `DetailReader` turns a `Rest` into one `app.AddTimeout`, removed when the selection moves again, when the tab is hidden (`Hidden`), when no row is selected (`Cleared`) and on `Release`; the ticket check makes a late timeout harmless anyway. The rule needs no clock: the timer's firing is its input, so the facts run without `FakeTimeProvider`.

### 2. One read at a time per tab, the latest request held

`Ask` while a read runs holds the request and answers `Wait`; `Ended`, called on the UI thread when the read finishes whether it was answered, dropped or failed, starts the held request only if its row is still selected. A move forgets the held request (its rest will ask), as do a hidden tab and a cleared selection. `DetailReader` keeps the newest copy of the selected row, so a held request reads the row as it is when it starts. Nothing is cancelled for the selection moving on: a killed git can leave `index.lock` behind, and every git run already ends at `ProcessRunner`'s limit, so a stuck read holds the pane back only until then. Only the tab's disposal cancels a read, as before. An answer for a row the selection has left is still dropped; the request numbering that dropped an answer older than one shown is removed, since reads no longer overlap and it could not trigger.

### 3. A worktree's independent facts together

`WorktreeAsync` starts the origin record, the merge state (origin's default branch, then the merge check, which depends on it) and the commits or changed files, then awaits them all. Each is still read through `OncePerFolder` and fails on its own as unavailable. At most two git processes run for a row at once.

### 4. The pane keeps its own reads, outside `ReadSlots`

The detail pane does not share the scan's `ReadSlots`. A `ReadSlots` belongs to one scan or enrichment and is disposed when it ends, so sharing would need a long-lived pool and a new owner for it. With one read at a time per tab the pane already runs at most two git processes per tab, so a pool would bound nothing; and in a shared pool the selected row's read would queue behind a full scan's eight slots on F5 or the reload after an action, just when the user looks at the pane, and "Detail never delays the listing" would gain a mirror image, the listing delaying the detail.

## Risks / Trade-offs

- [150 ms before the pane fills after a keypress] → short of what reads as a lag; a refresh, a show and the first row read at once.
- [A slow read delays the next row's detail] → only the row selected when it ends is read next, and git's run limit bounds the wait.
- [The timer and the tab's lifetime] → the timeout is removed on hide, clear and release, and its callback reads nothing once the tab is disposed.
- [No Terminal.Gui test drives `DetailReader`] → its rules are `DetailRequests`' facts; the owner's run of the finished stack samples `Get-Process git` while holding Down.
