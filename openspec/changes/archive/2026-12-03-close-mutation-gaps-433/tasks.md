# Tasks

**Implement with:** Claude Opus 5.5 (`claude-opus-5-5`) at low effort.

Each fact is red against its mutant: apply the issue's replacement by hand, see the fact fail, revert. Commit per step.

## 1. Facts

- [x] 1.1 A check one minute old says "checked 1m ago" (`Wording.Checked`, `ago <= TimeSpan.FromMinutes(1)`).
- [x] 1.2 `here --help` says what the description is for (`CommandLine` line 51, `""`).
- [x] 1.3 A refused draft id says what it refused and what a draft id needs (`DraftId` line 17, `$""`).
- [x] 1.4 A drafts folder that cannot be read offers none and logs the failure (`LaunchDrafts` lines 54 and 56). Done with a new `InMemoryState.FailNextDraftRead`.
- [x] 1.5 F6 with one draft keeps what was typed (`OffersAnotherDraft`, `>= 1`).
- [x] 1.6 Discarding the middle of three drafts shows the one after it (`WizardDrafts.Without`, `true ? 0` and `Shown * remaining.Count`).
- [x] 1.7 A fixed folder fills in a worktree draft on its current branch (`WizardState` line 103).
- [x] 1.8 A wizard opened without drafts has an empty description (`WizardState` line 113).

## 2. Rewrites

- [x] 2.1 `WizardDrafts.Next` steps on whenever there is a draft; `None.Next()` is `None`. `Count > 0`, held by the new `WizardDraftsShould`.
- [x] 2.2 `WizardState.FilledFrom` clears the filter for every origin and selects the draft's row on its own.
- [x] 2.3 `start-draft` reads its argument with `GetRequiredValue`.

## 3. Release

- [x] 3.1 0.24.3-preview.1 and an Internal line in `CHANGELOG.md`. Made a release, 0.24.3, at the owner's request.

## 4. Check

- [x] 4.1 Stryker scoped to the changed Core files: every listed mutant Killed or gone. Instead of applying each replacement by hand, the scoped run (`Wording`, `CommandLine`, `LaunchDrafts`, `WizardDrafts`, `WizardState`, `DraftId`) tested every mutant on those lines: 458 killed, 12 survived, all static-initialiser string mutants in `Wording`'s key tables, which the release rule leaves to the weekly run.
- [x] 4.2 `dotnet build -c Debug`, `dotnet test -c Debug --no-build` at the solution and `dotnet format --verify-no-changes` pass (5,119 tests, none failed, 10 skipped; Pester 221 passed).

## Workflow follow-up

- Archive the change in the same pull request (`/opsx:archive`) and verify that `openspec validate --all --strict` passes.
- Open the pull request with Why, Benefit and What changed, saying it closes #433.
