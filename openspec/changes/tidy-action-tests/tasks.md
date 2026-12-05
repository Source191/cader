# Tasks

**Implement with:** Sonnet 5.5 at high effort.

- [x] 1.1 Replace the held folder's fixed wait with a count of tries. (done: `FakeFolders.DeleteAttempts` and `WhenDeleteAttemptedAsync`.)
- [x] 1.2 Delete the copies, the misplaced claim test and the wiring read-back. (done.)
- [x] 1.3 Assert whole outcomes in `DeleteSessionHandlerShould`, `AdoptSessionHandlerShould` and `CloseEmptyTerminalsHandlerShould`. (done.)
- [x] 2.1 Add the pass's missed cases that are not bugs; a new test that fails goes under "Found later". (done for 6 of 8; none failed. Left: one close sorting all four lists, and `SessionTabs` with a reused shell id.)
- [x] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests. (all passed.)
- [x] 2.3 Archive the change and tick step 16. (archived in #469.)
