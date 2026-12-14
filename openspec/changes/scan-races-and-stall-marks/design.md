# Design

## Context

See proposal.md for why.

- **Git failures:** `GitCli.RunOrThrowAsync` throws `GitException(message, inUse)` for any non-zero exit; `RunAsync` already answers exit -1 with "the folder ... does not exist" when Windows refuses to start git in a missing folder (`ErrorDirectory`, 267). For a branch git does not know, `git rev-list --count refs/heads/gone --not --remotes` exits 128 with "fatal: ambiguous argument 'refs/heads/gone': unknown revision or path not in the working tree." (checked 13 December 2026, git 2.56.1.windows.2).
- **The scan's fallbacks:** `WorktreeInventory` runs a worktree's counts through `unreadableWorktrees` (`OncePerFolder`: record once a run, answer a fallback row with zero counts and the folder still existing) and a free branch's count through `uncountableBranches` (answer null, so the branch row is left out).
- **Marks:** `Heartbeat.Mark(CodeName, Action)` times UI-thread work; `TableBody.Apply` (a view input), `DetailReader` (a detail landing) and `LayoutAndDrawMarks` (layout and drawing) use it. Unmarked today: `ConsoleScreen.Every` (the ticker and every other repeating timer), `ClearLater`, the end of `TableBody.TriggerLoad`'s callback outside `Apply` (`loading--`, `FrameChanged`, `AskForDetail`), `LaunchWizardDialog`'s trust timer and posted callbacks, and `SettingsDialog`'s.
- **Terminal.Gui warnings:** `TerminalGuiBridge` records `TerminalGuiReported(Level, Raiser, Failure)`, the raiser from the call stack; Core cannot reference Terminal.Gui, so the composition root hands it `Logging`'s type.

## Goals / Non-Goals

**Goals:**
- No failed line for a race Cader caused; every UI-thread callback of the console's own marked; a warning that says where focus was.

**Non-Goals:**
- Stopping the race itself (cancelling a running scan when an action starts): the reload after the action already supersedes the scan's rows (`A scan's rows never replace those of a later scan`).

## Decisions

1. **`GitException.Gone`.** A second flag beside `InUse`, set by `GitCli` when the run answered the missing-folder result or git's stderr holds "unknown revision or path not in the working tree" for a `refs/` argument Cader built. The words are matched in the adapter, the one place git's words are read, as "Permission denied" already is. *Alternative:* `IFolders.DirectoryExists` after a failure in the inventory; it covers the folder but not the branch, and is a second read racing the same deletion.

2. **`OncePerFolder` takes a "quiet" predicate.** `RunAsync` gains a `Func<Exception, bool> expected` (passed as `exception is GitException { Gone: true }` by `WorktreeInventory`): an expected failure answers the fallback without recording. The worktree's fallback for a gone folder sets `FolderExists: false`, so the row reads as gone until the reload drops it. *Alternative:* not catching Gone at all; it would fail the whole repository's read.

3. **One marking helper for the console's callbacks.** `Tui\UiWork` (or methods on the existing `ScreenContext`): `Invoke(CodeName, Action)` and `Every`/`After(TimeSpan, CodeName, Func<bool>)` that wrap `app.Invoke` and `app.AddTimeout` in `Heartbeat.Mark`. Names: the ticker `RefreshWhatIsDue`, the status clear `MessageDismissed`, a load's end the state's type, the wizard's `TrustAgain`, the settings dialog's callback by its input type. A `SourceConventionsShould` fact fails for `app.Invoke(` or `AddTimeout(` in `Source191.Cader.Tui` outside the helper (and the heartbeat's own timer). *Alternative:* marking at each call site by hand; the convention test is what keeps the next one marked.

4. **The focused view from the composition root.** `TerminalGuiBridge` takes a `Func<CodeName?>` the composition root builds over Terminal.Gui's focused view (`app.Navigation?.GetFocused()` or its 2.6.0 equivalent, checked in task 3.1), answering `CodeName.For(view.GetType())`; `TerminalGuiReported` gains `Focused`. A type's name is code, not anything typed. The line reads "terminal.gui Warning from View.InvokeCommands, focus TableView".

## Risks / Trade-offs

- [Git's words change] → a missed match records a failure, as today; the words are pinned by a `GitCli` integration test against real git.
- [Gone hides a real fault] → only a missing folder or an unknown `refs/` argument is quiet; a corrupt index or a permission error is still recorded.
- [Marking adds allocations on hot timers] → `Mark` takes a cached `CodeName` and a static lambda where it can; the allocation budgets (`TestDoubles\Allocations`) guard the ticker.
- [Reading focus from a logger on another thread] → Terminal.Gui logs from the UI thread in the cases seen; the reader tolerates a null and never throws (the bridge must never fail).
