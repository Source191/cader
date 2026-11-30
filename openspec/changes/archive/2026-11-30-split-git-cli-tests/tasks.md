# Tasks

**Implement with:** Opus 5.5 at low effort.

## 1. Split the class

- [x] 1.1 `GitCliIntegrationShould` becomes `GitCliWorktreesShould`, `GitCliStatusShould`, `GitCliPullShould`, `GitCliBranchesShould`, `GitCliCommitCountsShould` and `GitCliRepositoryMarksShould` over the abstract `GitCliTests`; `windows-processes.md` names the new class. Verify: the same 37 test names pass, the same total passes, and the Infrastructure tests' time before and after is in the pull request.

## Workflow follow-up

- Archive the change in its pull request.
