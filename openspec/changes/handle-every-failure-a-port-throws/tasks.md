# Tasks

**Implement with:** Sonnet 5.5 at high effort.

- [ ] 1.1 Red: `LaunchServiceShould.ReportAWorktreeAddThatRanOutOfTimeAsAFailure`, a Theory over a time-out and a start failure. Green: `LaunchService` catches both.
- [ ] 1.2 Red: `HereCommandRunnerShould.ExitOneWhenTheStartRunsOutOfTime`. Green: `ClaudeCli.StartBackgroundAsync` answers `Failed`.
- [ ] 1.3 Red: `BaseFetchesShould.NeverFaultWhenGitCannotStart`. Green: the early fetch catches a start failure.
- [ ] 1.4 Red: `OriginPrunerShould.RecordATimedOutPruneOnceAsAFailure`. Green: the prune records a time-out and a start failure.
- [ ] 1.5 Red: `EditorLocatorShould.AnswerMissingWhenVswhereFailsOrCannotStart`. Green: `EditorLocator` answers Missing.
- [ ] 1.6 `UiAutomationTabsShould.AnswerFalseWhenUiAutomationRefusesAWindow`: unverified, no test or code change; owner check in the pull request.
- [ ] 2.1 `Version` 0.27.0-preview.8 and a Fixed line in `CHANGELOG.md` ending with the pull request number.
- [ ] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests.
- [ ] 2.3 Archive the change and tick step 6 in `openspec\implementation-plan.md`.
