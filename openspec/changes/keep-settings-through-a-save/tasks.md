# Tasks

**Implement with:** Opus 5.5 at high effort: settings, where a wrong fix loses the user's choices.

Each possible bug is confirmed red first; a row whose test passes against the current code is dropped and noted here.

## 1. Custom editor arguments

- [ ] 1.1 Red: `CommandArgumentsShould.SplitWhatItJoinedForAnArgumentWithAQuoteOrNothingInIt`, a Theory over a quote, a quote with a space, an empty argument and a lone quote. Green: `Join` quotes them and doubles a quote inside; `Split` reads `""` inside quotes as a quote.
- [ ] 1.2 `CommandArgumentsShould.JoinAnEmptyArgumentAsTwoQuotes`, pinning the line the dialog shows.

## 2. A toggle saved while a dialog opened

- [ ] 2.1 Red: `SaveSettingsHandlerShould.KeepAToggleWhoseSaveWasRunningWhenTheDialogOpened`, holding the toggle's write. Green: `SaveSettings` carries its scope and the handler applies only that scope's members to the current settings.
- [ ] 2.2 `SaveSettingsHandlerShould.SaveOnlyTheScopesMembers`, a Theory over every scope, and the `DialogEffects` line that passes the scope.

## 3. A repeated root

- [ ] 3.1 Red: `SettingsViewShould.SaveTheScopedSettingWhenAnotherSavedSettingIsInvalid`, opening the worktree root's dialog over settings that list a root twice. Green: `Settings.Resolve` keeps a root once.

## 4. Release and checks

- [ ] 4.1 `Version` 0.27.0-preview.5 and a Fixed line in `CHANGELOG.md` ending with the pull request number.
- [ ] 4.2 `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts`, `Assert-ClaudeContextBudget.ps1`, `openspec validate --changes --strict`, `/review-test-quality` on the touched tests.
- [ ] 4.3 Archive the change and tick step 3 in `openspec\implementation-plan.md`.
