# Tasks

**Implement with:** Opus 5.5 at medium effort.

## 1. The verdict

- [ ] 1.1 `Assert-JobsPassed.Tests.ps1`: all succeeded passes; any failed, cancelled or unexpectedly skipped job fails naming it; a skip `gate` asked for passes; a failed `gate` fails even with the rest skipped. Verify: red first, then `Assert-JobsPassed.ps1` makes `Invoke-Pester test\Scripts` green.

## 2. The jobs

- [ ] 2.1 `pipeline.yml` becomes `gate`, `tests`, `scripts`, `package`, `check`, `release` and `handoff`; `setup-build` replaces `build-test-pack`. Verify: `actionlint`, and this pull request's run is green, with `check`'s time in the pull request.
- [ ] 2.2 `checks.md` and its evidence, CONTRIBUTING and MAINTAINING describe the jobs. Verify: `Assert-ClaudeContextBudget.ps1 -Root .`, and a search finds no `build-test-pack` outside the archive and the evidence.

## Owner checks

- After the merge: the next push to `main` that changes `Version` publishes its release from the new jobs.
- The next Dependabot pull request that touches the tool gets its version bump.

## Workflow follow-up

- Archive the change in its pull request.
