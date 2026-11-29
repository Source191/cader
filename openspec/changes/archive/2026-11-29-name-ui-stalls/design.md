## Context

See proposal.md, Why. `Heartbeat.Mark(CodeName, Action)` times work Cader runs and keeps the longest since the last beat; `Beat` judges lateness and records `UiThreadStalled` or `UiThreadStalledRunning`. Terminal.Gui runs layout and drawing inside its own main-loop iteration, which Cader does not call, so no `Mark` can wrap it. `FrameChanged` sets the whole window to redraw after every load, detail answer and launch step.

## Decisions

### 1. Begin and end marks for work Cader does not call

`Heartbeat.Begin(CodeName)` and `End()` keep a stack of open marks (nesting as `Mark` does), timed and kept exactly as `Mark` keeps its work; `Mark` becomes `Begin`, run, `End` in a `finally`, and `End` answers the time it kept, which the draw counts take. The console begins a mark when the window starts laying out or drawing and ends it when that finishes. The spike (task 1.1, decompiled with ilspycmd and observed in the headless terminal, recorded in `terminal-gui.md`) found no application event that starts a pass, so layout is the window's `SubViewLayout` to `SubViewsLaidOut`, and a draw is the window's first `ClearingViewport` or `DrawingSubViews` to the application's `LayoutAndDrawComplete`, which comes after the screen is written (the largest part of a forced redraw). `Tui\LayoutAndDrawMarks` holds the rules (a draw begins once per pass; a pass that only laid out ends no draw) and names the work `View.Layout` and `View.Draw`.

Alternative considered: a stopwatch around `app.Run`'s iteration through a custom driver; rejected as far more code for the same answer.

### 2. The collector's pause through a delegate

`Heartbeat` takes a `Func<TimeSpan>` answering the process's total collector pause, wired to `GC.GetTotalPauseDuration` in the composition, and keeps the reading at each beat; a stall line carries the difference. A duration is a fact the privacy rules allow.

### 3. Drawing counted like a refresh part

Each draw pass adds its duration to a `DurationSample` (`PerformanceCounts.Draws`, with no wrapper of its own) written with the periodic counts once the console has drawn (`draws since start console: runs, median, p95, longest`), so a drawing cost that never reaches a freeze still shows.

## Risks / Trade-offs

- [Marking every draw adds work to every frame] → two timestamps and a comparison per pass; `Allocations` facts keep it allocation-free.
- [The spike finds no event pair that brackets a whole pass] → it found one pair for layout and a first-of-two start for drawing, so the fallback (marking each top-level view's draw) was not needed.
- [A pass abandoned after drawing (the application stopping) raises no `LayoutAndDrawComplete`] → the draw stays open until the next pass ends it, timed only since the last beat; it happens only as the console closes.
- [A dialog's own drawing] → outside both marks; the window under it is still marked.
