# Tasks

**Implement with:** Opus 5.5 at medium effort.

Each possible bug is confirmed red first; a row whose test passes against the current code is dropped and noted here.

## 1. Rows that share a session id

- [x] 1.1 Red: `SessionsViewShould.ListTwoRowsThatShareASessionId`. Green: rows ordered by their sessions' attention directly. (confirmed: `ToDictionary` threw; fixed.)
- [x] 1.2 Red: `SessionActivityShould.TolerateTwoRowsWithOneSessionId`. Green: earlier states looked up per id. (confirmed: threw; fixed.)
- [x] 1.3 Red: `StateTransitionNotifierShould.TolerateTwoRowsWithOneSessionId`. Green: the same, ringing once. (confirmed: threw; fixed, ringing once.)

## 2. Processes

- [x] 2.1 Red: `ProcessTreeShould.StopAtACycleOfParentIdsThroughAnUnmeasuredChild`. Green: visited ids. (confirmed: the stack overflowed and ended the test host; fixed.)

## 3. Listings

- [x] 3.1 Red: `ClaudeAgentsListingShould.SkipANullOrWronglyTypedRowRatherThanFailTheListing`. Green: rows read one by one. (confirmed for `null`, a number and wrongly typed members; a pid given as text already reads, as the web defaults read numbers from text.)
- [x] 3.2 Red: `AzureDevOpsPullRequestsShould.SkipARowWithAPropertyOfTheWrongType`. Green: wrong types skip the row. (confirmed: the whole listing failed; fixed.)
- [x] 3.3 Red: `ClaudeTranscriptsShould.AnswerNoMessagesWhenTheProjectsFolderCannotBeListed`. Green: the listing failure reads as none. (confirmed: `UnauthorizedAccessException` escaped; fixed.)

## 4. The wizard's roots

- [x] 4.1 `RepositoryCatalogueShould.ListEachRepositoryOnceWhenARootIsSavedTwice`. (dropped: passes already, as step 3's `Settings.Resolve` reads a root once; the test stays as a guard.)
- [x] 4.2 Red: `RepositoryCatalogueShould.SkipARootThatCannotBeRead`. Green: a root that throws is left out. (confirmed: threw as the wizard opened; fixed.)

## 5. Release and checks

- [x] 5.1 `Version` 0.27.0-preview.7 and a Fixed line in `CHANGELOG.md` ending with the pull request number. (0.27.0-preview.7, #458.)
- [x] 5.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests. (all passed.)
- [x] 5.3 Archive the change and tick step 5 in `openspec\implementation-plan.md`. (archived in #458.)
