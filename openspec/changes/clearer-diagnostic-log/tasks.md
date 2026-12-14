# Tasks

**Implement with:** Opus at high effort; the close handler runs on Windows' thread inside a five-second limit and must not deadlock with the UI thread or the log's lock; the rest is plumbing the convention tests hold.

## 1. Words and summaries

- [ ] 1.1 `ChildCommandWordsShould`: `reflog` and `show` are on git's list; `ChildCommandShould`: `git reflog show --date=unix --format=... refs/heads/fix-123` reads as git `reflog show`.
- [ ] 1.2 `GitCliShould`: a failed `git status` throws `GitException` with `Command` git `status` and `ExitCode` 128; `ExceptionSummaryShould`: the summary adds "git status exit 128" and holds no message text or folder.

## 2. Slow lines and interval counts

- [ ] 2.1 `RefreshCountsShould`: a 4.6 s pull-request refresh is counted with no line, a 16 s one has a line; a 3.4 s scan still has one; rewrite both comments that argue from the old 5-second Sessions cadence (the class summary and `Slow`'s).
- [ ] 2.2 `DurationSampleShould`: `RunsSinceMark` counts runs after the last `Mark()` and starts at zero.
- [ ] 2.3 `DiagnosticLineShould`: a count line reads "70 runs, 30 since the last mark"; at a mark a line with none since is left out; at exit, in the crash file and in a report every line is kept.
- [ ] 2.4 `PeriodicCountsShould`: the timer writes at a mark and then marks (fake `TimeProvider`).

## 3. Start facts and stops

- [ ] 3.1 `DiagnosticLogShould`: an off-to-on change writes the start facts with the current time and the current terminal size before the next event; on-to-on writes nothing extra; the in-memory log gains no second `Started`.
- [ ] 3.2 `CrashRecorderShould`: a normal return records `Stopped(Quit, ran)` then writes the counts; a crash records no stopped line.
- [ ] 3.3 `CloseHandlingShould` (Application, the handler body behind a seam): it records `Stopped(ClosedWithTab, ran)` and writes the counts once, and a quit after it writes nothing more (the latch); it never waits on the UI thread (a fake that blocks the UI fails the test by timeout).
- [ ] 3.4 Composition: `ConsoleComposition` registers `PosixSignalRegistration.Create(PosixSignal.SIGHUP, ...)` over the handler and disposes it as the console returns; verify by hand in the hand-off check (close the tab with the log on) and record the result as a dated bullet in `windows-processes.md` with its evidence in `docs\verified-facts`.

## 4. Launch steps

- [ ] 4.1 `LaunchTimingShould`: stage reports at fake times give one `LaunchTimed` with each step's duration when disposed; steps not reported are left out; a throw still records the steps so far.
- [ ] 4.2 `StartSessionHandlerShould`: a launch records one `LaunchTimed` beside its effect line; `DiagnosticLineShould`: "launch steps fetching 785 ms, creating worktree 2274 ms, starting Claude Code 1744 ms, opening tab 150 ms".

## 5. Documents and release

- [ ] 5.1 Update `.claude\rules\diagnostics.md` and `docs\performance-monitoring.md` (the new lines, the per-part slow time, the interval figure).
- [ ] 5.2 Raise `Version` to the next free 0.27.0 preview and add the `CHANGELOG.md` line ending with the pull request's number; `dotnet build -c Debug`, `dotnet test -c Debug --no-build` and `dotnet format --verify-no-changes` pass.

## Workflow follow-up

- Owner check: switch the log on in a running Cader, launch a session, close Cader's tab, and read the start facts, the launch steps, the stopped line and the exit counts in the log.
- Archive the change in the pull request that completes it.
