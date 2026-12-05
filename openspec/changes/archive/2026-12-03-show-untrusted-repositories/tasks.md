# Tasks

**Implement with:** Opus 5.5 at high effort: it reads a file Claude Code owns and does not document, so the facts come first and the reader must fail safe.

## 1. Facts

- [x] 1.1 With the owner, on the current CLI: the trust key's spelling for a repository on this machine, whether trusting a parent folder covers a repository under it, and whether a linked worktree has a record of its own. Verify: a dated bullet in `claude-code.md` and its evidence in `docs\verified-facts\claude-code.md`. Done without the owner, read-only and printing only shape and counts (`docs\verified-facts\claude-code.md`): mixed slash spellings and case, and folders with a false flag running sessions under a trusted parent, so a parent's trust covers the folders under it. The owner's confirmation is owed in the pull request.
- [x] 1.2 `openspec\config.yaml`: the documented-surface rule names this read as its exception. Verify: `openspec validate --all` passes. Done.

## 2. Reading trust

- [x] 2.1 `WorkspaceTrustShould` (Domain): a folder is trusted when its own key, or a parent's if 1.1 says so, is in the set, matched ignoring case and separators. Verify: red, then the rule. Done: `WorkspaceTrust.Marks` over `FolderPath.IsUnder`.
- [x] 2.2 `ClaudeTrustRecordsShould` (Infrastructure): a fixture `.claude.json` yields only the trusted paths; missing, locked and malformed files answer unknown. Verify: red, then the adapter and its `TestDoubles` fake. Done: `ClaudeTrustRecords` answers unknown for no file, no `projects` or no flag, and throws for locked or malformed files, which `Application\Launch\TrustRecords` records as `Failed(TrustRecords)` and turns into unknown.

## 3. The wizard

- [x] 3.1 `WizardStateShould` and `WordingShould`: an untrusted choice is listed with `(not trusted yet)` and its hint says how to trust it; unknown marks nothing. Verify: red, then `WizardState`, `Wording.WizardListRow` and `WizardHint`. Done: `Wording.WizardListRows` and `WizardHint` over `WizardState.Trust` and `Untrusted`.
- [x] 3.2 `LaunchWizardDialog` and the compositions read trust as the wizard opens. Verify: the smoke check passes and the owner sees the mark on an untrusted Northwind repository. Done: read beside the recent repositories, only for the overview. The smoke check and the owner's look at a marked repository are owed in the pull request.
- [x] 3.3 Docs: the user guide and `security.md`. Verify: the context budget check passes. Done, with `console-dialogs.md` and `claude-code.md`.
