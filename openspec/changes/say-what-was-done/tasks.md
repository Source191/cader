# Tasks

**Implement with:** Opus 5.5 at medium effort.

- [ ] 1.1 Red: `StartSessionHandlerShould.ReportTheStartedSessionWhenItsTabIsRefused`. Green: the start catches the refusal and answers `StartedWithoutATab`.
- [ ] 1.2 Red: `RenameSessionHandlerShould.ReportTheRenameWhenTheReopenedTabIsRefused`. Green: `RenamedWithoutItsTab`.
- [ ] 1.3 Red: `OpenTabHandlerShould.OpenATabAgainAfterTheTerminalRefusedTheLastOne`. Green: a refused tab's pending registration is removed.
- [ ] 1.4 Red: `UpdateCheckShould.OfferAFoundReleaseWhenTheRecordCannotBeWritten`. Green: publish first, then write.
- [ ] 1.5 Red: `ClaudeCliShould.NameTheExitCodeWhenAResumeFailsSilently`. Green: the exit code when claude says nothing.
- [ ] 1.6 Words and tones for the two new outcomes, pinned in `WordingOfOutcomesShould` and `StatusTonesShould`.
- [ ] 2.1 `Version` 0.27.0-preview.9 and a Fixed line in `CHANGELOG.md` ending with the pull request number.
- [ ] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests.
- [ ] 2.3 Archive the change and tick step 7 in `openspec\implementation-plan.md`.
