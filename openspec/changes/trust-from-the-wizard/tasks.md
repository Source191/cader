# Tasks

**Implement with:** Opus 5.5 at medium effort: one key, one tab script and its wording, on patterns that exist.

## 1. The tab

- [ ] 1.1 `TabScriptsShould`: the trust tab runs Claude Code in the folder with its message, the folder name quoted, and no wizard text. Verify: red, then `TabScripts` and its `Wording`.

## 2. The wizard

- [ ] 2.1 `WizardViewShould`: F7 on a marked choice answers `OpenTrustTab(folder)` and keeps the state; on an unmarked one it does nothing. Verify: red, then `WizardInput`, `WizardView` and `WizardEffect`.
- [ ] 2.2 `LaunchWizardDialog`: the button shows only for a marked choice, F7 opens the tab unawaited, and trust is read again as the design settles. Verify: the smoke check and the owner's check on an untrusted Northwind repository.
- [ ] 2.3 Docs: the user guide. Verify: the context budget check passes.
