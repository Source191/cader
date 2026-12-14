# Proposal

## Why

Two kinds of line in the owner's diagnostic log of 13 December 2026 cannot be acted on as they stand:

- **Failures Cader caused itself.** "failed Load WorktreeInventory: GitException" came 10 seconds after a session and its worktree were deleted (21:29:12) and 5 seconds after a branch was deleted (21:56:22): a scan that had already listed the worktree or branch went on to read it after the action removed it, and git failed. Nothing was wrong, but the line reads as a fault, and because a folder's failure is recorded only once a run, a real failure in that folder later would go unrecorded.
- **A 1.77-second freeze nobody can explain.** At 22:35:47 the UI thread stalled for 1,766 ms with "longest marked work View.Draw 21 ms": the work that froze it was not marked. Several things the console runs on the UI thread are not marked: the console's repeating timers (the refresh ticker among them), the timers that clear a success from the status line, the end of a load beyond applying its rows, and the dialogs' callbacks. Two Terminal.Gui warnings "from View.InvokeCommands" came with the two key presses queued behind that freeze, and the log cannot say which view raised them.

## What Changes

- **A worktree or branch removed while a scan reads it is not a failure.** When git says the worktree's folder or the branch has gone, the scan treats it as gone (the worktree row reads its folder as gone, the branch gets no row) and records nothing; a failure of any other kind is recorded as today.
- **Every piece of work the console runs on the UI thread is marked,** so a freeze always names what ran: each timer callback and each callback posted to the UI thread goes through the heartbeat's marking, named by what it does. "No marked work ran" then means Terminal.Gui or the terminal itself.
- **A Terminal.Gui warning names the view that had focus** by its type's code name (for example `TableView`), beside the Terminal.Gui method that raised it; still no text from Terminal.Gui's message.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `worktree-management`: a worktree or branch removed during a scan is read as gone, not failed.
- `diagnostics`: a stall line can name every piece of UI-thread work the console runs; a Terminal.Gui warning names the focused view.

## Impact

- **Implement with:** Opus at medium effort; git's words for a missing ref are matched in the adapter beside the existing ones, and the marking is plumbing a convention test can hold.
- **Code:** `GitException` (a `Gone` flag beside `InUse`), `GitCli` (the missing folder and git's unknown-revision words set it), `WorktreeInventory` and `OncePerFolder` (a gone answer is not recorded), `Tui\ConsoleScreen`, `TableBody`, `DetailReader`, `LaunchWizardDialog`, `SettingsDialog` (marked callbacks through one helper), `TerminalGuiReported` and `TerminalGuiBridge` (the focused view), `DiagnosticLine`, a `SourceConventionsShould` fact, `.claude\rules\diagnostics.md`.
- **Release:** `Version` to the next free 0.27.0 preview and a `CHANGELOG.md` line.
- **Owner check:** the next freeze or Terminal.Gui warning in the log names its work or view; deleting a session's worktree while the Worktrees tab rescans leaves no failed line.
- **Out of scope:** finding and fixing the cause of the 22:35:47 freeze and of the two warnings, which this change makes findable; cancelling a running scan when an action starts; multiple Claude accounts beyond naming a session's owner.
