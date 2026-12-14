# Proposal

## Why

Reading the owner's diagnostic log of 13 December 2026 took subtraction, guesswork and the source code, where the log should have answered on its own:

- **A run with no version:** the log was switched on part-way through process 76004, so its lines carry no start line, and nothing says which version they came from.
- **A run with no end:** 76004's last line is at 22:25:39 and the next process started 33 seconds later, with no exit counts and nothing saying why it ended. Since .NET 10 the runtime no longer handles the console's close event, so closing Cader's tab ends it at once and its exit write never runs ([.NET 10 breaking change](https://learn.microsoft.com/dotnet/core/compatibility/core-libraries/10.0/sigterm-signal-handler)).
- **Counts since start only:** every ten minutes 41 lines of figures since the process started, unchanged ones included; what happened in the last ten minutes needs two blocks subtracted by hand.
- **An unlabelled program:** `git reflog show`, run for each branch's creation, is counted as plain "git" because `reflog` is not on the list of words (669 runs and 136 failures in the hour, unlabelled).
- **Noise:** the pull-request refresh is recorded as slow beyond 3 seconds, but its median is 3 to 4.6 seconds and no row ever waits for it, so most of the log's event lines say nothing.
- **Totals that hide their parts:** a launch is one line ("StartSession ... in 8707 ms") with no split between fetch, worktree, Claude Code and tab, and a failed git read names `GitException` with no subcommand or exit code.

## What Changes

- **Switching the log on writes the start facts,** with the time of switching, so every stretch of log says which versions wrote it.
- **Cader records how it stopped:** a stopped line on quitting (with how long it ran), and closing its tab or window is handled, so the line ("closed with its tab") and the exit counts are written within Windows' five seconds.
- **The counts give the last ten minutes:** each count line at a mark adds how many runs fell in the ten minutes before it, and a line with no runs in them is left out at the mark (the exit write, the crash file and a problem report keep every line).
- **`reflog` and `show` join git's words,** so `git reflog show` is counted as itself.
- **The pull-request refresh is slow beyond 10 seconds,** the other refresh parts still beyond 3.
- **A launch records its steps:** one line after each launch from the wizard giving how long fetching, pulling, creating the worktree, starting Claude Code and opening the tab each took, with no names.
- **A git failure names git's subcommand and exit code** in its summary, from Cader's fixed list of words, never git's message.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `diagnostics`: the start facts on switching on, the stopped line and the close handling, interval counts, the reflog word, the pull-request refresh's slow line, launch steps, and git failures' subcommand and exit code.

## Impact

- **Implement with:** Opus at high effort; the close handler runs on a thread of Windows' making inside a five-second limit and must not deadlock with the UI thread or the log's lock; the rest is plumbing convention tests hold.
- **Code:** `ChildCommandWords`, `RefreshCounts` (a slow line per part), `DurationSample` or `ProcessCounts` (runs since the last mark), `DiagnosticLine`, `PeriodicCounts`, `StartFacts` and `DiagnosticLogSwitch` (record on switching on), `CrashRecorder` and a new `Stopped` event, `Composition\ConsoleComposition` (the `PosixSignalRegistration` for `SIGHUP`), `GitException` and `GitCli` (command and exit code), `ExceptionSummary`, `StartSessionHandler` and `LaunchService` (step times), `.claude\rules\diagnostics.md`, `docs\performance-monitoring.md`.
- **.NET references:** [PosixSignalRegistration.Create](https://learn.microsoft.com/dotnet/api/system.runtime.interopservices.posixsignalregistration.create) with `PosixSignal.SIGHUP`, which on Windows is the console's close event, given five seconds ([HandlerRoutine timeouts](https://learn.microsoft.com/windows/console/handlerroutine#timeouts)).
- **Release:** `Version` to the next free 0.27.0 preview and a `CHANGELOG.md` line.
- **Owner check:** switch the log on in a running Cader, launch a session, close Cader's tab, and read the start facts, the launch steps, the stopped line and the exit counts in the log.
- **Out of scope:** recording a stop Windows gives no notice of (End task, a crash outside .NET's reach); the counts' since-start figures, kept as they are; multiple Claude accounts beyond naming a session's owner.
