# Tasks

**Implement with:** Sonnet 5.5 at high effort. Step 4 of `openspec\implementation-plan.md`; compact only where it says. Each task is red, green, refactor, with a commit per step.

## 1. The install script

- [ ] 1.1 A missing `gh` or `az.cmd` is asked about on its own after the prerequisites, No by default, with `winget install --id GitHub.cli` and `Microsoft.AzureCLI` (both `--exact --source winget`); after az, the extension with `az extension add --name azure-devops --yes`, by the full path found. Verify: `Install.Tests.ps1` with everything mocked.
- [ ] 1.2 Not asked with `-SkipPrerequisites`, without winget or in a non-interactive session; a failed one is said and Cader is still installed. Verify: `Install.Tests.ps1`.
- [ ] 1.3 Record both ids, their scope and installer type in `winget.md` (read 30 November 2026: both WiX MSI) and `docs\verified-facts\winget.md`. Verify: `Assert-ClaudeContextBudget.ps1 -Root .`.

## 2. The setup facts

- [ ] 2.1 `SetupFactsReaderShould`: each tool's `ProgramLocation` reads as its path or not found. Verify: the test.
- [ ] 2.2 `ConfigRowsShould`: the two rows follow the Claude bell row and neither counts as setup to do. Verify: the test and `WordingOfConsoleShould`'s counts.

## 3. The words

- [ ] 3.1 `WordingOfConfigShould`: each row's value, tooltip and Enter's advice (install command, sign-in command, restart Cader). Verify: the test.
- [ ] 3.2 `WordingOfDetailShould`: the pane's PR line for every `PullRequestGap`, none for `NoPullRequest`, a closed switch. Verify: the test; a worktree's and a branch row's pane.

## 4. Documentation

- [ ] 4.1 Composition and `SceneHost`; README and user guide name both as optional and what each adds; `Version` and the CHANGELOG line. Verify: every check in the plan's Rules.

## Owner checks

- On a machine without `gh`, the install's question, and the Config rows before and after installing it.

## Workflow follow-up

- Archive the change in its pull request and tick step 4.
