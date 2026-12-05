# Tasks

**Implement with:** Sonnet 5.5 at high effort.

- [x] 1.1 Red: `LaunchServiceShould.ReportAWorktreeAddThatRanOutOfTimeAsAFailure`, a Theory over a time-out and a start failure. Green: `LaunchService` catches both. (confirmed: both escaped; fixed.)
- [x] 1.2 Red: `HereCommandRunnerShould.ExitOneWhenTheStartRunsOutOfTime`. Green: `ClaudeCli.StartBackgroundAsync` answers `Failed`. (confirmed: the time-out escaped `ClaudeCli` and crashed `cader here`; fixed in `ClaudeCli`, as the port promises a result.)
- [x] 1.3 Red: `BaseFetchesShould.NeverFaultWhenGitCannotStart`. Green: the early fetch catches a start failure. (confirmed: the task faulted; fixed.)
- [x] 1.4 Red: `OriginPrunerShould.RecordATimedOutPruneOnceAsAFailure`. Green: the prune records a time-out and a start failure. (confirmed for both; fixed.)
- [x] 1.5 Red: `EditorLocatorShould.AnswerMissingWhenVswhereFailsOrCannotStart`. Green: `EditorLocator` answers Missing. (confirmed for a time-out and a start failure; a non-zero exit was already Missing, kept as `AnswerMissingWhenVswhereExitsWithAnError`.)
- [x] 1.6 `UiAutomationTabsShould.AnswerFalseWhenUiAutomationRefusesAWindow`: unverified, no test or code change; owner check in the pull request. (unverified.)
- [x] 2.1 `Version` 0.27.0-preview.8 and a Fixed line in `CHANGELOG.md` ending with the pull request number. (0.27.0-preview.8, #459.)
- [x] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests. (all passed; `StartSessionHandlerShould.ReleaseTheHoldWhenTheLaunchThrows` now throws an `InvalidOperationException`.)
- [x] 2.3 Archive the change and tick step 6 in `openspec\implementation-plan.md`. (archived in #459.)
