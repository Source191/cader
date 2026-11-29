# Tasks

**Implement with:** Sonnet 5.5 at low effort: one port answer split in three and one cache rule in `SessionRowEnricher`, each pinned by a sociable test over `FakeProcessRunner` and `FakeTimeProvider`, with no design choice left open.

Built on the stack, after `lighter-git-reads` (#391) and `fewer-background-polls` (#392), as step 9a of `openspec\implementation-plan.md`. Each task is red, green, refactor, with a commit per step.

## 1. Not keeping a failed read

- [x] 1.1 `GitCliShould.AnswerNotARepositoryWhenGitSaysSo` (exit 128, "fatal: not a git repository") and `AnswerFailedForAnyOtherFailure` (exit 128 with another message, and exit -1 for a vanished folder): `IGit.LocateAsync` answers `GitLocationRead` (`Located`, `NotARepository`, `Failed`); `GitCliIntegrationShould`'s located and outside facts from #391 move to the new answer. Commit.
- [x] 1.2 Red: `SessionRowEnricherShould.AskAgainAfterAFailedFolderRead`: a first enrichment whose `rev-parse` fails, then a second five seconds later (`FakeTimeProvider`) whose `rev-parse` answers the Northwind.Orders checkout; the fake runner saw two `rev-parse` runs and the second row is `InRepository` under Northwind.Orders. Verify it fails against the current cache. Commit.
- [x] 1.3 Green: `LocateAsync` stores an answer only when it did not come from a failed read; `SessionRowEnricherShould.KeepAFolderOutsideARepositoryForTheWindow` (one `rev-parse` across two enrichments five seconds apart, and two once 30 seconds have passed) passes before and after. Commit.
- [x] 1.4 `SessionRowEnricherShould.ShowTheLastGoodAnswerWhenAReadFails` (the owner's decision): a folder located at 10:00, then a failed read at 10:01, shows the 10:00 answer and is asked again at the next refresh. Commit.

## 2. Release

- [x] 2.1 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` one preview step above `main` and add a CHANGELOG `Unreleased` entry under Fixed (a session no longer shows as outside its repository for 30 seconds after one failed git read). Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate retry-a-failed-session-folder-read --strict`. Commit.

## Workflow follow-up

- Archive the change in the pull request that completes it.
