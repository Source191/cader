# Tasks

**Implement with:** Sonnet 5.5 at medium effort: four facts in existing test classes and a scoped Stryker run; no production code.

Each fact kills a mutant that is already in the code, so it passes at once; the red step is the mutation made by hand.

## 1. The reset wording

- [x] 1.1 `WordingOfResetShould.AskToResetThePowerShellProfileWithItsOnAndOff`: `Ask(new UserConfig(RunPowerShellProfile: true), ResetTarget.PowerShellProfile)` is `Put back to the default, and save?` then `  PowerShell profile: on -> off`. Verify: it passes, and fails with `"on"` and `"off"` swapped by hand in `WordingOfReset.cs:59`. Commit. (passes; fails with on and off swapped.)

## 2. The facts Stryker could not credit

- [x] 2.1 `ProblemReportViewShould.OpenWithAnEmptyTitleAndNoProblem` opens `ProblemReportState.Open(Default)` inside the fact. Verify: it fails with `string.Empty` changed by hand in `ProblemReportState.cs:8`. Commit. (fails with the title text changed.)
- [x] 2.2 `ListSelectionShould.StartWithTheFilterClosed`: `Alphabetical.EmptyList()`, made in the fact, is not editing a filter and has none. Verify: it fails with `FilterEditing: true` by hand in `ListPolicy.cs:17`. Commit. (fails with FilterEditing true.)

## 3. The lookup slots

- [x] 3.1 Remove `await slots.WaitAsync();` in `PullRequestCatalogue.cs:217` by hand and run `PullRequestCatalogueShould`; then run `dotnet stryker --mutate "**/PullRequestCatalogue.cs" --skip-version-check` from `test\Source191.Cader.Core.Tests`. Verify: if both kill it, record it as a runner result to watch and write nothing; if the scoped run lets it survive, find why and add the fact that kills it. (the hand removal fails RunAtMostFourLookupsAtOnce and the scoped run killed it with that fact (60 killed, 0 survived), so nothing is written; a runner result to watch.)

## 4. Checks

- [x] 4.1 Record the run, the seven mutants and what closed each in the ledger in `docs\verified-facts\mutation-testing.md`. Verify: `.github\scripts\Assert-ClaudeContextBudget.ps1 -Root .` passes. (a sub-bullet after #388's; budget passes.)
- [x] 4.2 Run `dotnet build -c Debug`, `dotnet test test\Source191.Cader.Core.Tests -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate close-mutation-gaps-after-preview-17 --strict`. Verify: all pass. (4509 passed; format and validation clean.)

## Workflow follow-up

- Archive the change in the pull request that completes it.
