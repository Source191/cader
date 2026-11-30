---
paths:
  - "src/Source191.Cader.Core/Application/Detail/**"
  - "test/Source191.Cader.Core.Tests/Application/Detail/**"
  - "**/DetailPane*.cs"
  - "**/DetailReader*.cs"
  - "**/TableDetail*.cs"
  - "**/DetailContent*.cs"
  - "**/DetailLine*.cs"
  - "**/WordingOfDetail*.cs"
  - "**/SessionActivity*.cs"
---

# The detail pane

What is under the Sessions and Worktrees tables, how it is read and set out.

## Detail pane

- **What it shows:** under the Sessions and Worktrees tables `Tui\DetailPane` shows what the selected row does not. A definition's `Detail` is a `Tui\TableDetail<TRow>`: `Pane` over an `Application\Detail\IDetailSource<TRow>` (`SessionDetails` and `WorktreeDetails` over `DetailLoader`, each fact failing on its own as `Unavailable`), or `None` on Config.
- **`DetailReader`** (`DetailReader<TRow>.For`, a no-op `None` for a tab with no pane) owns the pane, its `DetailRequests`, the key last asked for, the rest's timeout and the token that drops a read (only) when the tab is disposed; `TableBody` adds its `Views` and compares its `Current` around a load.
- **Reads:** `DetailRequests` answers a `DetailStep`: a move reads after a 150 ms rest (`app.AddTimeout`, removed on a move, hide, clear or release), a refresh or show at once; one read per tab, the latest request held meanwhile starting if still selected. Outside `ReadSlots`.
- **Fixed height:** the source states the most lines it takes, so the table never jumps; `DetailRequests` shows an answer only while its row is selected.
- **Words and layout:** `Wording.Detail` words a `DetailContent`: a session's facts in five rows of two columns, the left two of the pane's three columns wide, then Account and Description, seven rows (`Wording.SessionFactRows`); a worktree's in four rows of up to three columns (`Wording.WorktreeFactRows`), then its commits or changed files. `DetailLayout` sets it out at the pane's width.
- The help's Pane section comes from `Wording.SessionsPane` and `WorktreesPane`.
