# Tasks

**Implement with:** Opus at high effort; a new dialog reducer, a Terminal.Gui list with tick boxes and headings that must fit 120 x 36, and a removal that deletes sessions before their worktrees. Start only once `auto-tidy-worktrees` is merged.

## 1. Spike

- [ ] 1.1 Spike in `tools\` (not shipped): a `ListView` over a custom `IListDataSource` on Terminal.Gui 2.6.0 draws lines in mixed tones with bold headings, and a reducer-driven selection can skip the headings; record the result as a dated bullet in `terminal-gui-dialogs.md` with its evidence in `docs\verified-facts`. If it cannot, stop and propose a revised dialog layout before task 4.

## 2. The judgement's chosen mode (domain)

- [ ] 2.1 `TidyReasonShould`: each reason's `Severity` is Minor, NeedsForce or Never as design decision 1 lists; `Session` splits into `RunningSession` and `StoppedSession`.
- [ ] 2.2 `TidyDecisionShould` in `TidyMode.Chosen`: a hand-made merged branch and one finished an hour ago qualify; ignored files and a stopped session qualify with their minor loss named; changes, commits at risk, leftover files, a lock, a running session and outside the roots still keep; `Automatic` is unchanged (the auto-tidy facts still pass).

## 3. Which lines, and the snapshot

- [ ] 3.1 `TidyUpLinesShould`: `Listed` takes orphan, broken and empty rows, ok, locked and branch rows flagged gone, closed or left behind or whose pull request merged, and sessions whose folder has gone; never origin, elsewhere or a row in progress; lines come grouped Worktrees, Branches, Leftover folders, Sessions, empty groups left out, A to Z within a group.
- [ ] 3.2 `TidyUpLinesShould`: each line's state is Ready, Minor or Blocked from the chosen judgement, with ignored files read only for worktrees that otherwise qualify (an `IGit` fake counts the reads).
- [ ] 3.3 `LatestWorktreesShould`: it answers `NotScannedYet` until a scan publishes, then the rows and `HasSomethingToTidy`; `ConsoleLoadsShould`: a scan publishes it.

## 4. Carrying out the choice

- [ ] 4.1 `TidyUpHandlerShould` in chosen mode: a ticked worktree with a stopped session deletes the session (job removed, description forgotten, tab closed) before the worktree and its branch; a stale session's job is removed; a line that now needs force is kept and named in the outcome; the outcome counts sessions.
- [ ] 4.2 `WordingOfOutcomesShould`: the sentence adds sessions and says what was kept and why, leaving out a count of none.

## 5. The key and the dialog reducer

- [ ] 5.1 `SessionsViewShould` and `WorktreesViewShould`: T raises `OpenTidyUp` on both tabs whatever the filter or selection; add `OpenTidyUp` as an `IDialogEffect` with its `EffectRoutingShould` line and both key lists' `KeyHelp` line (`KeyHelpParityShould`).
- [ ] 5.2 `KeyBarShould` (or the existing bar facts): T Tidy up sits before n New session on both tabs only while `HasSomethingToTidy`, and both rows fit 120 columns with every other conditional key shown.
- [ ] 5.3 `TidyUpViewShould`: the selection starts on the first item and steps over headings; Space ticks and unticks a Ready or Minor line and does nothing on a Blocked one; Enter answers `Remove` with the ticked items in order, or `NothingTicked`; Esc answers `Close`; PageDown moves a page of items.
- [ ] 5.4 `WordingShould`: each line's reason text for every `TidyReason`, the headings, the hint row, nothing to tidy up, still scanning and nothing ticked.

## 6. The Tui dialog

- [ ] 6.1 `TidyUpFitShould`: 116 x 34 at 120 x 36, the list's rows the dialog's height less chrome and the hint row, and too small below the supported floor as `WizardFit` refuses.
- [ ] 6.2 `TidyUpDialog` and `TidyUpControls` bound to the reducer under a `binding` guard; `DialogEffectsShould`: `OpenTidyUp` builds the lines off the UI thread with the working spinner, says still scanning or nothing to tidy up without opening, and dispatches `TidyUp(lines, Chosen)` on `Remove`.
- [ ] 6.3 Smoke script at 120 x 36 against made-up Northwind repositories under a temporary root: forty lines scroll with the buttons in view, Space ticks, Esc changes nothing; no key that saves settings is pressed.

## 7. Docs and release

- [ ] 7.1 User guide: the Tidying up section gains the dialog, its ticks and T; `console-dialogs.md` gains a bullet for the tidy-up dialog; `Assert-ClaudeContextBudget.ps1` passes.
- [ ] 7.2 `Version` to the next free 0.27.0 preview and a `CHANGELOG.md` line ending with the pull request's number.
- [ ] 7.3 `dotnet build -c Debug`, the full test suite, `dotnet format --verify-no-changes` and `openspec validate tidy-up-dialogue` pass.
- [ ] 7.4 Owner checks, in the pull request: T from both tabs on the owner's own backlog; the hand-made gone branches start ticked; a worktree with a stopped session deletes both; the dialog reads well at 120 x 36.

## Workflow follow-up

- Archive the change in the pull request that completes it, after `auto-tidy-worktrees` is archived.
