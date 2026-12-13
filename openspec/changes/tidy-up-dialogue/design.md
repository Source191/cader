# Design

## Context

See proposal.md for why. This change builds on `auto-tidy-worktrees`, which adds `Domain\TidyDecision` (with `TidyFacts`, `TidyReason`, `MergeEvidence`), `TidyUpHandler` re-reading facts as it acts, `TidyUpOutcome` and the remembered created branches.

What else it relies on:

- **Dialogs with rules are reducers** bound to their controls (`console-dialogs.md`): `WizardView`/`WizardControls` and `SettingsView`/`SettingsControls` are the pattern; a dialog effect is routed by `IDialogEffect` to `Tui\DialogEffects`.
- **A key that reads another tab's rows:** Enter on a worktree consults the Sessions rows through `IConsultsSessions` and `ConsoleView.OpenSession`. The Worktrees rows have no such door from the Sessions tab yet.
- **Session deletion** (`DeleteSessionHandler`) removes the job, forgets its description, closes its tab and waits for its shell, then removes a Cader-created worktree through `WorktreeRemover`.
- **Terminal.Gui 2.6.0 dialogs:** six rows of chrome with buttons, focus set from `Initialized`, `ListView` selection reset on a new source (`terminal-gui-dialogs.md`). Whether `ListView`'s marking draws a usable tick box beside headings the selection skips has not been verified.

## Goals / Non-Goals

**Goals:**
- One list of lines, judged by the same domain rules as automatic tidying up, in a dialog that opens the same way from either tab.
- The dialog's state is a pure reducer; the Tui only draws and binds.

**Non-Goals:**
- Forcing from the dialog. `D` and its typed name stay the only way to force.
- Respecting the tab's filter: the dialog is a review of everything finished.

## Decisions

### 1. A chosen mode of the same judgement

`TidyDecision.For` gains a `TidyMode` (`Automatic` or `Chosen`). In `Chosen`, `NotCreatedHere` and `FinishedRecently` do not keep, and `IgnoredFiles(n)` and `StoppedSession(name)` become *minor losses* the line names rather than reasons to keep. Every other reason still keeps. `TidyReason` gains `Severity` (`Minor`, `NeedsForce`, `Never`) so the dialog reads one property to decide ticked, tickable or not. `Session(ListedName)` splits into `RunningSession` (Never) and `StoppedSession` (Minor).

*Alternative:* a separate dialog-only rule set. Rejected: two rule sets would drift, and "nothing can be lost" must mean one thing.

### 2. The lines are built off the UI thread, then the dialog opens

`T` on either tab raises `OpenTidyUp`, an `IDialogEffect`. `DialogEffects` runs `TidyUpLines.BuildAsync` off the UI thread: it reads the latest Worktrees rows from a new `Application\LatestWorktrees` (a `SharedSnapshot<IReadOnlyList<WorktreeRow>>` that `ConsoleLoads.ScanWorktreesAsync` publishes after each scan, or `NotScannedYet`), the latest session listing, the created records and, for each worktree that otherwise qualifies, its ignored files. It judges each with `TidyMode.Chosen` and opens the dialog through `app.Invoke` with the lines. A few seconds of ignored-file reads are shown as the status line's working spinner.

*Alternative:* route T through `ConsoleView` like `IConsultsSessions`. Rejected: the dialog needs facts no row holds (ignored files, created records), so a snapshot plus an off-thread build is simpler than threading rows between tabs.

**Which rows are lines** (`TidyUpLines.Listed`): health Orphan, Broken or Empty; or Ok, Locked or Branch with flag `Gone`, `Closed` or `LeftBehind`, or whose pull request is merged; and a `Session` whose folder no longer exists (the existing check behind "A session whose folder has gone is not resumed"). Origin and Elsewhere never.

**Whether T is on the bar** comes from the same snapshot: `LatestWorktrees` also publishes `HasSomethingToTidy` (any row `Listed` would take, before ignored files are read), which `WordingOfConsole` reads for both tabs' bars as `R Resume` reads whether a stopped session is listed.

### 3. The dialog reducer

`Application\Views\TidyUpView.Reduce(TidyUpState, TidyUpInput)` over `TidyUpState(IReadOnlyList<TidyLine> Lines, ImmutableHashSet<string> Ticked, int Selected)`. `TidyLine` is a closed record: `Heading(TidyGroup)` and `Item(Key, Name, Repository, TidyGroup, TidyLineState)` where `TidyLineState` is `Ready`, `Minor(TidyReason)` or `Blocked(TidyReason)`. Inputs: `Up`, `Down`, `PageUp`, `PageDown`, `Toggle`, `Confirm`, `Cancel`. Selection steps over headings with the same `ListPolicy.Selectable` the Config tab uses. `Confirm` answers `TidyUpEffect.Remove(chosen items)`, or `NothingTicked`; `Cancel` answers `Close`.

### 4. The Tui dialog

`Tui\TidyUpDialog` with `TidyUpControls`: a `ListView` over a source that draws each line as `[x]`/`[ ]`/`   ` (blocked), name, repository and reason in the line's tone, and headings in bold orange as the Worktrees table does. Ticking is the reducer's, so `ListView.AllowsMarking` is not used; the binder pushes state under a `binding` guard as `WizardControls` does. Its size comes from a `TidyUpFit` like `WizardFit`: the screen less two cells each side, so 116 x 34 at 120 x 36, the list taking all but six rows of chrome and one hint row. The first task is a spike to confirm a custom `IListDataSource` draws mixed tones and keeps the selection off headings in 2.6.0, with a verified fact recorded.

### 5. Carrying out the choice

`TidyUp` gains its mode and the chosen lines (`TidyUp(Lines, TidyMode.Chosen)`). `TidyUpHandler` judges each line again in `Chosen` mode; for a worktree with stopped sessions it first deletes each one as `DeleteSessionHandler` does (remove the job, forget its description, close its tab and wait for its shell) without that handler's worktree step, then removes the worktree as automatic tidying up does; for a stale session it removes the job and forgets its description. `TidyUpOutcome` gains `Sessions` and `Kept` (with the first kept line's name and reason), and its sentence says what was kept.

*Alternative:* call `DeleteSessionHandler.DeleteAsync` as is. Rejected: it would remove the worktree itself under the manual rules and ask about the branch, which the dialog has already settled.

## Risks / Trade-offs

- **[Ticking many lines removes them with one key]** → Only ticked lines go, the dialog shows each line's reason first, nothing needing force can be ticked, and each line is judged again as it goes.
- **[Ignored-file reads slow the dialog's opening on many worktrees]** → Read only for worktrees that otherwise qualify, in parallel within the scan's read slots; the working spinner shows meanwhile.
- **[A long list on a short terminal]** → The list scrolls; the spec's 40-line scenario is checked by the smoke script at 120 x 36.
- **[Deleting a stopped session loses its place in the Sessions tab]** → The line says so before it is ticked, and Claude Code keeps the transcript.

## Migration Plan

None: a new key and dialog. Archive `auto-tidy-worktrees` before this change, as this one adds to the capability it creates.
