# Tasks

**Implement with:** Opus at medium effort; documentation and a skill only, and the budget script checks the rule's size.

## 1. The rule

- [x] 1.1 Write `.claude\rules\test-quality.md` with `paths: test/**/*.cs`: the checklist, Cader's preferences (fakes first, NSubstitute where a fake is worse, Shouldly, `FakeTimeProvider`, `<Subject>Should`), the waits allowed in each suite, and the pointers to `/review-test-quality` and `mutation-testing.md`; verify `.github\scripts\Assert-ClaudeContextBudget.ps1 -Root .` passes.
- [x] 1.2 Add `test-quality` to CLAUDE.md's "Rules by area" and rewrite its TDD bullet to allow NSubstitute where a fake is worse; verify the budget script still passes.
- [x] 1.3 Make the same change to CONTRIBUTING.md's sociable-tests bullet and `test\Source191.Cader.TestDoubles\README.md`; verify `git grep -n "mocking library"` finds no remaining ban outside the archive and CHANGELOG.

## 2. The skill

- [x] 2.1 Write `.claude\skills\review-test-quality\SKILL.md`: file selection (arguments, then the branch's changed tests, then ask), checks Q1 to Q7, the missed-cases section, advisories, Cader's already-good list and the report format ending `TEST-QUALITY-FINDINGS: <n> MISSED-CASES: <n> ADVISORY: <n>`; verify it is listed as `/review-test-quality` in a new session. Done: the session listed it as soon as the file was written.
- [x] 2.2 Run `/review-test-quality` on `test\Source191.Cader.Core.Tests\Domain` and check the report follows the format and makes no edit (`git status` unchanged apart from this change). Done on `Domain\NewestReleaseShould.cs` only, since the full Domain review (59 files, 399 tests) is the first stage of the follow-up: the format held, no file changed, one Q6 and one missed case (blank recorded text) found.

## 3. Checks

- [x] 3.1 Run `openspec validate add-test-quality-rule` and `dotnet format --verify-no-changes`; both pass. Done: both pass, and the context budget holds.

## Workflow follow-up

- Open the pull request with Why, Benefit and What changed, then archive the change in it.
- Propose a separate change for what the first review finds.
