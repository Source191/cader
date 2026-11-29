# Tasks

**Implement with:** Opus 5.5 at medium effort: a small diagnostic addition, but it first needs a spike into Terminal.Gui 2.6.0's draw and layout events (decompiled with ilspycmd, as `terminal-gui.md` records), and the stall rules have subtle timing tests.

Each task is red, green, refactor, with a commit per step, except the spike. Heartbeat facts use `FakeTimeProvider`.

## 1. Spike

- [x] 1.1 Decompile Terminal.Gui 2.6.0 with ilspycmd and find the window events that begin and end a whole layout pass and a whole draw pass; observe them in a throwaway program in the headless terminal (a 250 ms timeout and a forced redraw). Record what was read and what was observed, with the date, in `.claude\rules\terminal-gui.md` (the decompilation and probe in `docs\verified-facts\terminal-gui.md`). Delete the throwaway program. Commit the rule file. Done 29 November 2026: no app event starts a pass, so layout is the window's `SubViewLayout` to `SubViewsLaidOut`, and drawing its first `ClearingViewport` or `DrawingSubViews` to `app.LayoutAndDrawComplete`, the screen write included.

## 2. Heartbeat

- [x] 2.1 `HeartbeatShould.NameWorkBegunAndEndedOutsideAMark` and `NestABeginInsideAMark`: `Begin` and `End`, with `Mark` built on them. Verify the existing `HeartbeatShould` facts still pass. Commit. Done, with `TimeAnEndOnlySinceTheLastBeat` and `BeginAndEndWithoutAllocating`; `End` answers the time it kept, for the draw counts.
- [x] 2.2 `HeartbeatShould.GiveTheCollectorsPauseSinceTheLastBeat` over a scripted `Func<TimeSpan>`: `UiThreadStalled` and `UiThreadStalledRunning` gain the pause; `DiagnosticLineShould` words it. Commit. Done: the line ends `gc paused N ms`; the composition passes `GC.GetTotalPauseDuration` here, since the constructor needs it.
- [x] 2.3 `PerformanceCountsShould.WriteTheDrawCounts`: a `DurationSample` for draws in `PerformanceCounts`, written by `PeriodicCounts` and the crash file. `DiagnosticEventsShould` still passes. Commit. Done: `PerformanceCounts.Draws` is the `DurationSample` itself, with no `DrawCounts` wrapper; the line is `draws since start console:`, written once the console has drawn (`LeaveTheDrawCountsOutBeforeTheFirstDraw`).

## 3. Screen wiring

- [x] 3.1 `ConsoleScreen` begins and ends `CodeName`s for layout and drawing on the events the spike found, adding each draw's time to the draw counts; the composition passes `GC.GetTotalPauseDuration`. Verify with the headless smoke check (`dotnet run -- smoke <exe> <worktree-folder>` from `tools\HeadlessTerminal`, exit 0); the owner sees the draw count line in the timing run at the implementation plan's checkpoint B (turning the log on is a saving key). Commit. Done: the begin-once and end-if-begun rules are `Tui\LayoutAndDrawMarks` (`LayoutAndDrawMarksShould`), naming `View.Layout` and `View.Draw`; `ScreenContext` carries the draw counts. The smoke check runs in CI, not locally; seeing a stall named and the draw line in a real session is deferred to checkpoint B.

## 4. Release

- [x] 4.1 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` one preview step above the previous step of the implementation plan and add a CHANGELOG `Unreleased` entry under Changed (stall lines name drawing, layout and the collector's pauses). Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate name-ui-stalls`. Commit. Done: 0.22.0-preview.63.

## Workflow follow-up

- Archive the change in the pull request that completes it.
