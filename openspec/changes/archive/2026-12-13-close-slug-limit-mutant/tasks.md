# Tasks

**Implement with:** Sonnet 5.5 at low effort: one `InlineData` in an existing Theory; no production code.

The case kills a mutant that is already in the code, so it passes at once; the red step is the mutation made by hand.

## 1. A slug at the limit

- [x] 1.1 `WorktreeSlugShould.LimitTheSlugsLength` gains `Refund retry policy for northwind orders`, kept whole as `refund-retry-policy-for-northwind-orders` (40 characters). Verify: it passes, and fails with `slug.Length < Longest` made by hand in `WorktreeSlug.cs:52`. Commit. (passes; fails with the mutant, `LastIndexOf` refusing start index 40.)
- [x] 1.2 Run `dotnet stryker --mutate "**/Domain/WorktreeSlug.cs" --skip-version-check` from `test\Source191.Cader.Core.Tests`. Verify: every mutant on lines 52 and 59 is killed. (all seven killed; line 40's survivors are the static `DeviceNames` set, stryker-mutator/stryker-net#3742, left to the weekly run.)

## 2. Checks

- [x] 2.1 Record the run and the mutant in the ledger in `docs\verified-facts\mutation-testing.md`. Verify: `.github\scripts\Assert-ClaudeContextBudget.ps1 -Root .` passes.
- [x] 2.2 Run `dotnet build -c Debug`, `dotnet test test\Source191.Cader.Core.Tests -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate close-slug-limit-mutant --strict`. Verify: all pass.

## Workflow follow-up

- Archive the change in the pull request that completes it.
