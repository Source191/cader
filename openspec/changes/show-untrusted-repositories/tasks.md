# Tasks

**Implement with:** Opus 5.5 at high effort: it reads a file Claude Code owns and does not document, so the facts come first and the reader must fail safe.

## 1. Facts

- [ ] 1.1 With the owner, on the current CLI: the trust key's spelling for a repository on this machine, whether trusting a parent folder covers a repository under it, and whether a linked worktree has a record of its own. Verify: a dated bullet in `claude-code.md` and its evidence in `docs\verified-facts\claude-code.md`.
- [ ] 1.2 `openspec\config.yaml`: the documented-surface rule names this read as its exception. Verify: `openspec validate --all` passes.

## 2. Reading trust

- [ ] 2.1 `WorkspaceTrustShould` (Domain): a folder is trusted when its own key, or a parent's if 1.1 says so, is in the set, matched ignoring case and separators. Verify: red, then the rule.
- [ ] 2.2 `ClaudeTrustRecordsShould` (Infrastructure): a fixture `.claude.json` yields only the trusted paths; missing, locked and malformed files answer unknown. Verify: red, then the adapter and its `TestDoubles` fake.

## 3. The wizard

- [ ] 3.1 `WizardStateShould` and `WordingShould`: an untrusted choice is listed with `(not trusted yet)` and its hint says how to trust it; unknown marks nothing. Verify: red, then `WizardState`, `Wording.WizardListRow` and `WizardHint`.
- [ ] 3.2 `LaunchWizardDialog` and the compositions read trust as the wizard opens. Verify: the smoke check passes and the owner sees the mark on an untrusted Northwind repository.
- [ ] 3.3 Docs: the user guide and `security.md`. Verify: the context budget check passes.
