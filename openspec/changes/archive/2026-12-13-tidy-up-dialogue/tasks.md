# Tasks

**Implement with:** Opus at high effort; a new dialog reducer and a removal that deletes sessions before their worktrees, with every line judged again as it goes.

## 1. The verdict (domain)

- [x] 1.1 `TidyVerdictsShould`: a line with nothing at risk is `Ready`; changes, commits at risk and leftover files are `Blocked` with `NeedsForce`; a lock and a running session are `Blocked` without; a running session is named before work at risk; add `TidyFacts`, `TidyKind`, `TidyVerdict`, `TidyBlock`, `MinorLoss` and `TidyVerdicts`. Done: no `TidyKind` was needed (the group is the dialog's, `TidyGroup`); `NeedsForce` lives on `TidyVerdicts` (Sonar refuses a type test on `this`), and a running session, lock, leftover files, changes, commits at risk, then ignored files not read is the order.
- [x] 1.2 `TidyVerdictsShould`: stopped sessions, ignored files and a last change within a day are `Minor`, all named together; ignored files only under bin, obj, .vs or TestResults (any case, any depth) are none; a change 25 hours ago and none known are not recent; add `TidyRules`. Done: `SessionNames` gives the stopped sessions value equality; ignored files git could not list are a block (`IgnoredFilesNotRead`), not a loss.

## 2. Which lines

- [x] 2.1 `TidyUpLinesShould`: `Listed` takes orphan, broken and empty rows, ok and locked worktrees and branch rows flagged gone, closed or left behind or whose pull request merged, and background sessions with no process whose folder has gone; never origin, elsewhere, a row in progress or a running session. Done in `TidyUpLines.GroupOf` and `StaleSessions`.
- [x] 2.2 `TidyUpLinesShould`: the facts of each line (commits at risk zero inside a merged head, stopped and running sessions in a worktree's folder, ignored files read only for a worktree that could go, counted by a fake `IGit`); lines come grouped Worktrees, Branches, Leftover folders, Sessions, empty groups left out, A to Z within a group. Done; facts read through the real `GitCli` over `FakeProcessRunner`.
- [x] 2.3 `LatestWorktreesShould`: `NotScannedYet` until a scan publishes, then the rows; `ConsoleLoadsShould`: a scan publishes them; `TidyUpLinesShould`: building before a scan answers not scanned yet. Done: `WorktreeScan` and `LatestWorktrees` over `SharedSnapshot`, held by `ConsoleLoadsShould.PublishTheScannedRowsForTheTidyUp` and the three `BuildAsync` facts in `TidyUpLinesShould` rather than a class of their own.

## 3. Carrying out the choice

- [x] 3.1 `TidyUpHandlerShould`: a leftover goes through the remove rules re-read from the disc (a file written since keeps it); a branch is deleted; a session whose folder has gone is removed and its description forgotten; the outcome counts each kind; add `TidyUp`, `TidyUpOutcome`, `KeptBecause`, and register the handler in `Composition.Handlers`. Done; `TidyCounts` and `KeptLine` carry the counts and kept lines; `Composition.Handlers` takes a `WorktreeRemover` and `EffectPorts` gains `CreatedWorktrees`.
- [x] 3.2 `TidyUpHandlerShould`: a worktree's stopped sessions are removed (job, description, tab) before the worktree; a worktree whose branch the remover keeps has it deleted with force; a session listed as running since keeps the worktree and names it; a git refusal keeps the line, is logged as `Failed(FailureSite.TidyUp, ...)` with no path or name, and the other lines still go. Done; the sessions are listed afresh, a stopped session already gone from the listing is not removed again, and a running one keeps the worktree as `RemovalReason.LiveSession`.
- [x] 3.3 `WordingOfOutcomesShould` and `StatusTonesShould`: the sentence counts worktrees, branches, folders and sessions, leaving out a count of none, and names the first kept line and its reason; Success with nothing kept, Warning with any kept. Done: every kept line is named, not only the first, and the tone is Notice (there is no Warning tone).

## 4. The key and the dialog reducer

- [x] 4.1 `TidyUpViewShould`: the selection starts on the first item and steps over headings; Space ticks and unticks a Ready or Minor line and does nothing on a Blocked one; PageUp and PageDown move by the rows given, staying on items; Enter answers `Remove` with the ticked items in order, or `NothingTicked`; Esc answers `Close`; Ready lines start ticked. Done, with `Selected(index)` for a click on the list (a heading or nothing keeps the selection); a page move passes a heading in the direction it goes.
- [x] 4.2 `SessionsViewShould` and `WorktreesViewShould`: T raises `OpenTidyUp` whatever the filter or selection; add `OpenTidyUp` as an `IDialogEffect`, its `KeyHelp` line in both key lists (`KeyHelpParityShould`, `EffectRoutingShould`). Done in both views directly, not `SharedKeys`, which the Config tab also answers.
- [x] 4.3 The Worktrees bar's first row ends with T Tidy up (before U Update) and both rows fit 120 columns (the existing bar facts). Done: the bar ends `Enter Open session`, `T Tidy up`, then U when a release is known.
- [x] 4.4 `WordingShould`: each line's text for every block and minor loss, the headings, the hint, nothing to tidy up, still scanning and nothing ticked. Done in `WordingOfTidyingShould`; the status messages are `NotScannedYet`, `NothingToTidy` and `NothingTicked`, with a Remove ticked button.

## 5. The Tui dialog

- [x] 5.1 `TidyUpDialog` bound to the reducer under a `binding` guard; `DialogEffects` builds the lines with `RunInBackground`, says still scanning or nothing to tidy up without opening, and dispatches `TidyUp` on `Remove` and shows nothing ticked on `NothingTicked` (`DialogEffectsShould` holds the flow is registered). Done; `DialogName.TidyUp` names its tab title, and `TidyUpLines` reaches `DialogEffects` from the composition and the README scene.
- [x] 5.2 Run the console headless (`tools\HeadlessTerminal`) at 120 x 36 against made-up Northwind repositories under a temporary root, with the Claude Code environment cleared: T opens the dialog, Space unticks, Esc changes nothing; no key that saves settings is pressed. Done instead as a smoke step (T, the dialog's tab title, Esc) over an empty leftover folder the pipeline now seeds, since a local run would read the owner's real config and repositories; the 120 x 36 look is left to the owner's checks.

## 6. Docs and release

- [x] 6.1 User guide: a Tidying up section under Worktrees with the dialog, its ticks and T; `console-dialogs.md` gains a bullet for the tidy-up dialog; `removing-worktrees.md` a bullet on the tidy-up's doors; `Assert-ClaudeContextBudget.ps1` passes. Done; `Assert-ClaudeContextBudget.ps1` passes.
- [x] 6.2 `Version` to the next free 0.27.0 preview and a `CHANGELOG.md` line ending with the pull request's number. Done: 0.27.0-preview.20, line ending (#493).
- [x] 6.3 `dotnet build -c Debug`, the full test suite, `dotnet format --verify-no-changes` and `openspec validate tidy-up-dialogue` pass. Done: build, every test (5,589 with 10 skipped), Pester (244), format and strict validation pass; `TidyRules.FinishedFor` joins the times `KeepRefreshTimesTogether` allows.
- [x] 6.4 Owner checks, in the pull request: T from both tabs on the owner's own backlog; the gone branches start ticked; a worktree with a stopped session deletes both; the dialog reads well at 120 x 36. In the pull request.

## Workflow follow-up

- Archive the change in the pull request that completes it, before `auto-tidy-worktrees` is implemented.
