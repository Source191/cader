## Context

See proposal.md, Why. `TableBody.TriggerLoad` runs the tab's load function on a pool thread and hands its one `ViewInput` to the reducer through `app.Invoke`, accepted only if `LoadSequence` says no later load has landed. Since `parallel-scan-reads`, `WorktreeInventory.ScanAsync` reads git alone, every repository's reads together in `ReadSlots`, and merges each repository's results in name order once every read has returned; `ConsoleLoads` then waits for the first sessions listing only to mark sessions (`WorktreeInventory.WithSessions`). Since `rescan-only-what-changed`, a repository's layout is read again only when it is stale (`LoadScope.Everything`, for F5 and the reload after an action, marks every repository), while each live worktree's counts are read every scan. The waiting indicator shows `Wording.WaitingText(ConsoleTab)` while the tab is shown, not loaded and with no banner; the counts row is rebuilt only when its parts change.

## Decisions

### 1. Progress as a prefix in name order, from a scan that reads more than one repository again

`ScanAsync` and `ScanEveryRepositoryAsync` take an `IProgress<ScanProgress>`: the rows of the longest run of repositories, in name order, whose reads have all returned, with how many repositories have been read (in any order) and how many there are. Only a prefix's rows are reported because a repository's orphans are judged against its own registrations and those before it, so a prefix's rows are exactly what the full scan will show for those repositories. The empty leftovers under a root, the worktree root's leftovers and the broken worktrees, which need every registration or belong to no repository, come only with the final rows. A prefix's rows take their pull requests and branch flags as the final rows do, from what the catalogue holds when they are reported (the scan starts its lookups only once every repository is merged, so the final rows may hold an answer that landed since); a merged pull request's count is held with the layout, so the final rows read none of them again.

A scan reports only when it reads more than one repository's layout again: the first scan, F5, the reload after an action and the five-minute safety net. A timed or heard rescan that reads one marked repository, or none, takes a second or less and reports nothing, so the title does not flicker every interval. The first report (0 of N, no rows) comes as soon as the roots are listed, then one each time a repository's reads return.

### 2. Rows wait for the first sessions listing, the count does not

The scan reads git alone, so its rows carry no sessions. `ConsoleLoads` hands the scan a `PartialWorktreeRows`, which turns each report into a `WorktreeRowsPartial` input for the tab: the count at once, and the rows only once the first sessions listing has returned (`LatestSessions.SessionsAsync`), marked with its sessions by `WithSessions`, so no row ever shows sessions from before that listing (`worktree-management`, "The worktrees are scanned as the console opens"). The rows it holds meanwhile are reported as the listing returns; one that lands after the scan's final rows is dropped by `LoadSequence`. The final rows are marked with the latest listing as before. `faster-start` starts that listing before the screen is built, which keeps the wait short.

### 3. Partial rows only while the table is empty

`WorktreesView` shows a `WorktreeRowsPartial`'s rows only while the list is not yet loaded (`ListSelection.LoadSoFar`, which keeps the selection as `Load` does but leaves the list unloaded); once final rows are shown, a later scan's progress changes only the title's count, never the rows, so a rescan never makes rows vanish and reappear. The count is a `ScanCount` in the view state, cleared by the final rows or a failure, and words the waiting text ("Scanning worktrees: 23 of 55 repositories") while no row has arrived and the title (", scanning 23 of 55 repositories") after. The waiting indicator shows while the tab is shown, not loaded, with no rows and no banner. `LoadSequence.AcceptPartial` takes a partial input for the newest ticket only, and never after that ticket's final input.

Alternative considered: merge a later scan's fresh prefix over the old rows; rejected as flicker-prone for little gain once rescans take a second or two.

### 4. The mark reads the tab's loads in flight

`TableBody` counts its own loads from `TriggerLoad` until their input reaches the UI thread, accepted or dropped, which covers every cause (start-up, the timer, a heard change, a show, F5, the reload after an action) and every tab, Config included; the reload after an action never reserves a `RunningLoads`, so asking those would miss it until the next redraw. `ConsoleScreen.FrameChanged` asks the shown tab's `Loading` and draws `Wording.CountsLine`, the counts joined by · and then a dim ↻ (`Wording.Refreshing`); a load's start and end call `FrameChanged`, so the mark appears and goes without a timer. The spinners are untouched, so the existing "no spinner for timed refreshes" requirements hold.

## Risks / Trade-offs

- [More redraws during a reporting scan] → one per repository read; with about 55 repositories that is 55 redraws in a few seconds, each measured by `name-ui-stalls`' draw counts.
- [A partial input arriving after a reload's final rows] → `LoadSequence` drops it; a fact orders them that way on purpose.
- [The prefix's flags are worked out once per report] → in memory, from the catalogue and the counts the layout holds; a count git could not make is asked again by the final rows.
