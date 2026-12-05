# Tasks

**Implement with:** Opus 5.5 at medium effort.

- [x] 1.1 Red: `StartSessionHandlerShould.ReportTheStartedSessionWhenItsTabIsRefused`. Green: the start catches the refusal and answers `StartedWithoutATab`. (confirmed: the refusal escaped as a failed start; fixed.)
- [x] 1.2 Red: `RenameSessionHandlerShould.ReportTheRenameWhenTheReopenedTabIsRefused`. Green: `RenamedWithoutItsTab`. (confirmed; fixed.)
- [x] 1.3 Red: `OpenTabHandlerShould.OpenATabAgainAfterTheTerminalRefusedTheLastOne`. Green: a refused tab's pending registration is removed. (confirmed: Enter answered NotFound; fixed.)
- [x] 1.4 Red: `UpdateCheckShould.OfferAFoundReleaseWhenTheRecordCannotBeWritten`. Green: publish first, then write. (confirmed: the write threw and the release was not offered; fixed.)
- [x] 1.5 Red: `ClaudeCliShould.NameTheExitCodeWhenAResumeFailsSilently`. Green: the exit code when claude says nothing. (confirmed: blank; fixed.)
- [x] 1.6 Words and tones for the two new outcomes, pinned in `WordingOfOutcomesShould` and `StatusTonesShould`. (done.)
- [x] 2.1 `Version` 0.27.0-preview.9 and a Fixed line in `CHANGELOG.md` ending with the pull request number. (0.27.0-preview.9, #460.)
- [x] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests. (all passed; `ScreenLoopShould` now fails its check with an unreadable record.)
- [x] 2.3 Archive the change and tick step 7 in `openspec\implementation-plan.md`. (archived in #460.)
