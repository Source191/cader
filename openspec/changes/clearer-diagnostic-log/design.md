# Design

## Context

See proposal.md for why.

- **Events and sinks:** `DiagnosticLog.Record` keeps an event and writes its `DiagnosticLine` to the sinks; the file sink writes only while `DiagnosticLogSwitch.IsOn()`. `StartFacts.RecordAsync` records `Started` once, after Claude Code's version is known or five seconds.
- **Counts:** `PerformanceCounts` holds `ProcessCounts`, `RefreshCounts` and `StallCounts`, each over `DurationSample` (runs, latest 1,000, longest). `PeriodicCounts` writes them every 10 minutes from a pool-thread timer; `CrashRecorder.GuardAsync` writes them when the console returns.
- **Labels:** `ChildCommandWords.Git` is the fixed list; `reflog` and `show` are missing, and `GitCli.BranchCreatedAtAsync` is the only `reflog` caller.
- **Launch:** `LaunchService` and `StartSessionHandler` report `LaunchStage` (`Fetching`, `Pulling`, `CreatingWorktree`, `StartingClaude`, `OpeningTab`) through `IProgress` for the status line.
- **Git failures:** `GitCli.RunOrThrowAsync` throws `GitException(message, inUse)`; `ExceptionSummary.From` reads type, Windows error number and frames.

## Goals / Non-Goals

**Goals:**
- Every stretch of log says what wrote it and how it ended; a mark says what happened in its ten minutes; no line that is routinely noise.

**Non-Goals:**
- Recording `End task` or a native crash: Windows gives no notice.
- Changing what a count line means since start.

## Decisions

1. **Start facts on switching on.** `DiagnosticLogSwitch` remembers whether it was last on; `DiagnosticLog` writes the held `Started` event's facts again, re-stamped with the current time and the terminal's current size, as the first file line after an off-to-on change. `StartFacts` keeps the event so it can be written again. *Alternative:* writing the original start line late; out of time order, and its terminal size may be stale.

2. **`Stopped` and the close handler.** A new `Stopped(StopKind, TimeSpan Ran)` event, `StopKind` `Quit` or `ClosedWithTab` (a closed enum). `CrashRecorder.GuardAsync` records `Quit` before its count write. `ConsoleComposition` registers `PosixSignalRegistration.Create(PosixSignal.SIGHUP, ...)`, whose handler (on a thread Windows makes) records `ClosedWithTab` and writes the counts, then lets the default handling end the process; it never touches the UI thread or awaits anything, and the log's lock is the only one it takes. A once-only latch keeps a quit and a close from both writing. *Alternatives:* `SetConsoleCtrlHandler` by P/Invoke (the same signal with more code); `AppDomain.ProcessExit` (not raised for this close since .NET 10).

3. **Runs since the mark.** `DurationSample` gains `RunsSinceMark` and `Mark()`; `PerformanceCounts.Snapshot` reads both, and `PeriodicCounts` marks after writing. `DiagnosticLine.Render` takes a `CountsWrite` (`AtMark`, `AtExit`, `InCrashFile`, `InReport`): at a mark, lines with no runs since the mark before are left out; elsewhere every line is kept. The line reads "counts since start git status exit 0: 70 runs, 30 since the last mark, median ...". The stall, draw and "process now" lines keep their shapes.

4. **Slow time per part.** `RefreshCounts.Slow` becomes `SlowFor(RefreshPart)`: 10 s for `PullRequestRefresh`, 3 s for the rest, a closed switch. Its comment's rationale (the 5-second Sessions cadence) is rewritten for today's 30-second default.

5. **Launch steps.** A `LaunchTiming` progress decorator in Application records the time between stage reports and, when the handler's `using` ends (success, failure or throw), records `LaunchTimed(IReadOnlyList<(LaunchStage, TimeSpan)>)`. The status line's progress is unchanged.

6. **Git's command on its exception.** `GitException` gains `Command` (a `ChildCommand` built from `ChildCommandWords.Git`, the same reduction counts use) and `ExitCode`; `ExceptionSummary.From` appends "git status exit 128" for a `GitException`. No message text is read. *Alternative:* passing the arguments; `ChildCommand` is the shape the privacy rules already allow.

## Risks / Trade-offs

- [The close handler runs out of time] → it writes counts (a few dozen short lines) and one event; a test bounds the write, and the owner check confirms it on a real close.
- [Two writes at once] → the counts writer already holds `DiagnosticLog`'s lock; the latch stops a second stopped line.
- [A longer count line] → it stays one line; `docs\performance-monitoring.md` gains the new figure.
