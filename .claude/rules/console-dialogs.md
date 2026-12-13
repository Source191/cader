---
paths:
  - "src/Source191.Cader.Tui/*Dialog*.cs"
  - "src/Source191.Cader.Tui/*Controls*.cs"
  - "src/Source191.Cader.Tui/Confirm.cs"
  - "src/Source191.Cader.Tui/OptionSelectors.cs"
  - "src/Source191.Cader.Tui/TypedAnswer.cs"
  - "**/Wizard*.cs"
  - "**/SettingsView*.cs"
  - "**/SettingsState*.cs"
  - "**/SettingsScope*.cs"
  - "**/SettingsInput*.cs"
  - "**/SettingsEffect*.cs"
  - "**/SettingsUpdate*.cs"
  - "**/SettingsField*.cs"
  - "**/SettingsBrowse*.cs"
  - "**/RepositoryPick*.cs"
  - "**/EditorPresets*.cs"
  - "**/TidyUp*.cs"
  - "**/PresetSearch*.cs"
  - "tools/HeadlessTerminal/*Smoke*.cs"
---

# The wizard and the settings dialogs

How the dialogs with rules are built. The Terminal.Gui facts under them are in `terminal-gui-dialogs.md`.

## Dialogs

- **The wizard is a reducer:** `WizardView.Reduce` over `WizardState`, opened on a `WizardOrigin` (`Anywhere` for `n`, or `Fixed` on a worktrees row's folder, `WizardOrigin.In`), whose `Chosen` answers a `RepositoryPick`; it returns a `WizardEffect` to launch, close or do nothing (`WizardEffect.None` and `WizardProblem.None` stand where a null would).
- **Its binder:** `WizardControls` holds the layout, each control event becomes a `WizardInput`, and the state is pushed back to the controls under a `binding` guard so the events that pushing raises are ignored.
- **Its size** comes from `WizardFit`: 80 wide and the screen's height less up to two rows for the overview (80 x 30 for one list row), 84 x 23 for a fixed folder; smaller, `DialogEffects.FitOrRefuse` shows `WizardTooSmall`.
- **Its form,** top to bottom under the repository list: name and description on one row (to fit 120 x 30), Where, the worktree base, Before branching (a three-option `OptionSelector` on the saved setting, changing only that session; its caption and last option must show at 120 x 36, which the smoke script checks), then the preview. `WizardControls.FormRows` is 17 and the `AnchorEnd` offsets above the preview count from it.
- **Trust marks:** the dialog reads `TrustRecords` beside the recent repositories as it opens (only from the overview) into `WizardState.Trust`; `Wording.WizardListRows` marks each choice `WorkspaceTrust.Marks` (`(not trusted yet)`) and `WizardHint` says how to trust `WizardState.Untrusted`. A mark never stops F5.
- **Trusting from the wizard:** F7 and the Trust in Claude Code button (shown only for a marked choice) answer `WizardEffect.OpenTrustTab`: the dialog dispatches `OpenTrustTab(folder, TrustReturn.Wizard)` through the screen, so the tab says to press F5 in the wizard, and reads trust again every `RefreshTimes.TrustAgain` while it is open (`WizardInput.TrustRead`).
- A fixed folder leaves out Where, the base and Before branching. Enter moves Base to Before branching, which keeps it, as a fixed folder's description does (`WizardView.Next`); Enter never starts.
- **A setting's dialog** is a reducer the same way: `SettingsView.Reduce` over `SettingsState`, scoped by a `SettingsScope` to the one value its Config row edits, held inside the saved settings so `Settings.Validate` checks it, bound by `SettingsDialog` and `SettingsControls`.
- **Roots:** every repository root row opens `SettingsScope.Roots`, all the roots one per line, where Browse (F3) runs Terminal.Gui's folder picker and `SettingsInput.FoldersChosen` adds each as a line for F5 to check; the worktree root's Browse replaces the field. `SettingsState.Browses` says which dialogs have it; `SettingsDialog` shows the button only while it is not `No`.
- **Open folder with** browses (F3, `SettingsBrowse.OneFile`) only while Custom is chosen, with `OpenDialog` in file mode showing folders and `.exe` files (`SettingsInput.FileChosen`).
- **Missing editors:** as it opens it asks `Application\EditorPresets` off the UI thread which of VS Code, Visual Studio and Rider cannot be found, applies the answer as `SettingsInput.PresetsLocated` through `app.Invoke` only while open, and retitles the choices from `Wording.Describe(EditorPreset, PresetSearch)` (`Rider (not found)`).
- **The tidy-up** (`T` on Sessions and Worktrees) is `TidyUpView.Reduce` over `TidyUpState`, bound by `TidyUpDialog`, a `ListView` of `Wording.TidyUpLineText` whose `KeyDown` turns the arrows, page keys, Space, Enter and Esc into `TidyUpInput`s; `DialogEffects` builds the lines off the UI thread (`TidyUpLines.BuildAsync`, from `LatestWorktrees` and `LatestSessions`) and dispatches `TidyUp` to its handler.
- **Untrusted start:** `DialogEffects.StartSession` dispatches `StartSession` with a continuation; a `StartSessionOutcome.NotTrusted` asks through `Confirm.Ask` (`DialogName.UntrustedStart`) only while `context.InFront`, naming the repository (`LaunchPlan.Repository`, whose trust a new worktree inherits), and its first button dispatches `OpenTrustTab` with `TrustReturn.NewSession` (`TabScripts.Trust`), so the tab says to press n; otherwise the red line alone, as `AskAboutBranch` falls back.
