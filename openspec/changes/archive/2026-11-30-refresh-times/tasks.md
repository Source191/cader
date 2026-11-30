# Tasks

**Implement with:** Sonnet 5.5 at medium effort. Step 5 of `openspec\implementation-plan.md`; no compaction. Each task is red, green, refactor, with a commit per step.

## 1. The times

- [x] 1.1 `RefreshTimesShould` pins every value as it is today. Verify: the test, before any field moves.
- [x] 1.2 Move each field, its reason with it, and delete the old one. Verify: the whole suite passes unchanged but for names.
- [x] 1.3 `SourceConventionsShould.KeepRefreshTimesTogether`, with the local ones listed by name and reason. Verify: a throwaway field fails it.
- [x] 1.4 `console-refreshing.md` names the class as the one home; `performance-monitoring.md` says 30 seconds. Verify: `Assert-ClaudeContextBudget.ps1 -Root .`; `git grep -n "every 5 seconds" -- docs src` finds only a chosen 5.

## 2. The health's word

- [x] 2.1 `WordingOfScreensShould` pins each health's word; `HealthWord` and the filter use a closed switch. Verify: the test, and an allocation fact (`TestDoubles\Allocations`) that filtering a loaded Worktrees list by health allocates nothing per row for the word.

## 3. Release

- [x] 3.1 `Version` and an Internal CHANGELOG line. Verify: every check in the plan's Rules.

## Workflow follow-up

- Archive the change in its pull request and tick step 5.
