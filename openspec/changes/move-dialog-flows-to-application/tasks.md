# Tasks

**Implement with:** Opus at medium effort: mechanical moves that the convention and new facts catch, with the background continuations moved unchanged rather than rewritten.

## 1. Effect routing in Application

- [ ] 1.1 Refactor: move `EffectRoute` and `EffectRoutes` from `Tui` to `Application\Effects`; drop `using Source191.Cader.Tui` from `EffectRoutingShould`, which passes unchanged
- [ ] 1.2 Red: `EffectBatchShould` (in `test\Source191.Cader.Core.Tests\Application\Effects`) over a recording `IEffectTarget`: routes each effect to its target method in order; stops with `BatchEnd.Stopped` after a leave and after a switch, running nothing after them; finishes with `BatchEnd.Finished` after consult, dialog, refresh and dispatch effects and after no effects
- [ ] 1.3 Green: `Application\Effects\IEffectTarget`, `BatchEnd` and `EffectBatch.Run`; `TableBody.Applying` calls it and redraws on `Finished`, its `Switch` keeping the redraw before the hand-over

## 2. The dialog port

- [ ] 2.1 Refactor: move `TypedAnswer` and `SolutionChoice` from `Tui` to `Application\Dialogs`
- [ ] 2.2 Add `Application\Dialogs\IDialogs` (one method per dialog class, as design.md lists) and the closed `WizardAnswer` (`Chosen`, `TooSmall`); add `FakeDialogs` to `TestDoubles`, answering from a script and recording each question's `DialogName`, title, words and buttons
- [ ] 2.3 Refactor: move `IEffectContext` to `Application\Effects` without `App` and `Diagnostics`; `TableBody` still implements it

## 3. Dialog flows in Application

Each task writes its facts in `DialogFlowsShould` (in `test\Source191.Cader.Core.Tests\Application\Dialogs`) against `FakeDialogs` and a recording `IEffectContext` before moving the flows it covers from `DialogEffects` into `Application\Dialogs\DialogFlows`. Each fact asserts the question asked (name, title, buttons) and what follows from the answer.

- [ ] 3.1 Red then green: a flow for every `IDialogEffect` and none for `StopSession` (moved from `DialogEffectsShould`); `ShowHelp` shows the context's help text; an effect with no flow shows `StatusMessage.NoDialogFor`
- [ ] 3.2 Red then green, the yes-or-no flows: `CloseEmptyTerminals`, `ClearDiagnosticLog`, `ConfirmDeleteBranch` and `AskToReset` dispatch on yes and show `Kept` on no; `AskToReset` on a setting already at its default shows `AlreadyDefault` and asks nothing
- [ ] 3.3 Red then green, the typed answers: `AskForNewName`, `AskForDescription` and `AskForAccountLabel` reduce their confirmed or cancelled input (a cancelled description shows `Kept`); `ConfirmForceRemove` names `ForceRemove` or `ForceDeleteBranch` by placement and reduces `ForceConfirmed` or `ForceCancelled`
- [ ] 3.4 Red then green, removals: `DeleteSession` asks first and runs nothing on no; on yes it runs the deletion in the background and a `BranchNotMerged` outcome asks about the branch, deleting it on yes and showing `BranchKept` on no; `RemoveWorktree` asks about the branch a `BranchKept` outcome leaves, with `CreatedHere` passed through
- [ ] 3.5 Red then green, the wizard: `TooSmall` shows `WizardTooSmall` with its numbers; `Chosen(Launch)` dispatches `StartSession`; `Chosen(Close)` does nothing; a `NotTrusted` outcome asks to trust only while the tab is in front, dispatching `OpenTrustTab(..., NewSession)` on yes and reporting the outcome otherwise; `EditSetting` dispatches `SaveSettings` on save and nothing on close
- [ ] 3.6 Red then green, the rest: `SelfUpdate` with a release known offers it and dispatches `StartUpdate` on yes, reducing `UpdateTabOpened` after an `UpdateStartedOutcome`; without one it asks in the background or says the check is off, and shows the running version's notes when read; `ShowProblemReport` dispatches `OpenProblemReport` or `CopyProblemReport`; `ShowMemory` shows the breakdown or `NothingToMeasure`; `FindSolution` opens one, asks about several and shows `NoSolution` for none

## 4. The terminal adapter and wiring

- [ ] 4.1 Red: `TerminalDialogsShould` (in `test\Source191.Cader.Core.Tests\Tui`) takes the three size facts from `DialogEffectsShould` over `TerminalDialogs.Fit(columns, rows, origin)`, asserting `WizardAnswer.TooSmall` with its numbers or the `WizardFit.Fits` it opens with
- [ ] 4.2 Green: `Tui\TerminalDialogs : IDialogs`, each method one call to its dialog class, the wizard checking `Fit` against the screen first; `TerminalDialogParts` for the wizard and settings dialogs' dependencies
- [ ] 4.3 Wire: `ConsoleComposition` builds `DialogFlows` and `TerminalDialogParts`; `ConsoleScreen.Frame` builds `TerminalDialogs` from its `IApplication` and gives it to each `TableBody`; `tools\ReadmeScene\SceneHost.cs` copies the same wiring
- [ ] 4.4 Remove what the move leaves unused: `Tui\DialogEffects`, `DialogEffectsShould`, and any helper only they used

## 5. Docs, checks and release

- [ ] 5.1 Name the new homes in `.claude\rules\effects-and-views.md`, `console-dialogs.md`, `config-tab.md`, `console-refreshing.md`, `updating.md`, `docs\verified-facts\console-screen.md` and `test\Source191.Cader.Core.Tests\README.md`; `Assert-ClaudeContextBudget.ps1` passes
- [ ] 5.2 Raise `Version` to the next preview and add the `CHANGELOG.md` line ending with the pull request's number
- [ ] 5.3 `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `Invoke-Pester test\Scripts` pass

## Workflow follow-up

- Archive the change in the pull request that completes it. The pull request lists an owner check: open each dialog once in the console (help, wizard, settings, reset, rename, description, account label, delete session, remove and force remove, branch, close empty, clear log, update, problem report, memory, solution) and see it behave as before.
