# Tasks

**Implement with:** Opus 5.5 at medium effort: one key, one tab script and its wording, on patterns that exist.

## 1. The tab

- [x] 1.1 `TabScriptsShould`: the trust tab runs Claude Code in the folder with its message, the folder name quoted, and no wizard text. Verify: red, then `TabScripts` and its `Wording`. Done: `TabScripts.Trust`, green, a cyan message and plain `claude` (the `/exit` check is still owed, so the message says to exit Claude Code). After `untrusted-start-dialog` (0.25.1), F7 dispatches its `OpenTrustTab` with `TrustReturn.Wizard`, so the tab says to press F5 in the wizard, and this change's own opener went.

## 2. The wizard

- [x] 2.1 `WizardViewShould`: F7 on a marked choice answers `OpenTrustTab(folder)` and keeps the state; on an unmarked one it does nothing. Verify: red, then `WizardInput`, `WizardView` and `WizardEffect`. Done; F7 on an unmarked or unknown choice falls to the reducer's fallback arm and does nothing.
- [x] 2.2 `LaunchWizardDialog`: the button shows only for a marked choice, F7 opens the tab unawaited, and trust is read again as the design settles. Verify: the smoke check and the owner's check on an untrusted Northwind repository. Done: the button follows each push, F7 dispatches `OpenTrustTab` through the screen, and the records are read again every `RefreshTimes.TrustAgain` (2 s) while the dialog is open. The smoke check and the owner's check are owed in the pull request.
- [x] 2.3 Docs: the user guide. Verify: the context budget check passes. Done, with `console-dialogs.md` and `security.md`.
