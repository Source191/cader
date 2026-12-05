# Tasks

**Implement with:** Opus 5.5 at medium effort.

Each possible bug is confirmed red first; a row whose test passes against the current code is dropped and noted here.

## 1. Rows that share a session id

- [ ] 1.1 Red: `SessionsViewShould.ListTwoRowsThatShareASessionId`. Green: rows ordered by their sessions' attention directly.
- [ ] 1.2 Red: `SessionActivityShould.TolerateTwoRowsWithOneSessionId`. Green: earlier states looked up per id.
- [ ] 1.3 Red: `StateTransitionNotifierShould.TolerateTwoRowsWithOneSessionId`. Green: the same, ringing once.

## 2. Processes

- [ ] 2.1 Red: `ProcessTreeShould.StopAtACycleOfParentIdsThroughAnUnmeasuredChild`. Green: visited ids.

## 3. Listings

- [ ] 3.1 Red: `ClaudeAgentsListingShould.SkipANullOrWronglyTypedRowRatherThanFailTheListing`. Green: rows read one by one.
- [ ] 3.2 Red: `AzureDevOpsPullRequestsShould.SkipARowWithAPropertyOfTheWrongType`. Green: wrong types skip the row.
- [ ] 3.3 Red: `ClaudeTranscriptsShould.AnswerNoMessagesWhenTheProjectsFolderCannotBeListed`. Green: the listing failure reads as none.

## 4. The wizard's roots

- [ ] 4.1 `RepositoryCatalogueShould.ListEachRepositoryOnceWhenARootIsSavedTwice`.
- [ ] 4.2 Red: `RepositoryCatalogueShould.SkipARootThatCannotBeRead`. Green: a root that throws is left out.

## 5. Release and checks

- [ ] 5.1 `Version` 0.27.0-preview.7 and a Fixed line in `CHANGELOG.md` ending with the pull request number.
- [ ] 5.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests.
- [ ] 5.3 Archive the change and tick step 5 in `openspec\implementation-plan.md`.
