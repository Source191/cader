# Tasks

**Implement with:** Opus 5.5 at high effort.

- [x] 1.1 Red: `AnnouncementsShould.LoseNoAnnouncementMadeWhileTaking`. Green: `SharedSnapshot.Exchange`. (confirmed: lost within a second; fixed.)
- [x] 1.2 `RunningLoadsShould.KeepAReservationThatAnUnreservedLoadStartedPast`: confirm, then leave for the owner. (confirmed; left for the owner, the test not committed.)
- [x] 1.3 Red: `UpdateCheckRuleShould.CheckWhenTheClockMovedBackSinceTheLastCheck`. Green: a future last check is due. (confirmed; fixed.)
- [x] 1.4 Red: `EditorLocatorShould.ChooseTheNewestRiderByVersionWhateverItsInstallPlace`. Green: rank by `build.txt`, with `RankARiderWhoseBuildCannotBeReadBelowOneWhoseBuildCan`. (confirmed: the Programs install won; fixed.)
- [x] 1.5 Red: `GitCliWorktreesShould.LocateTheCheckoutOfASubmodule`. Green: the common folder's name decides. (confirmed: the main checkout was the superproject's `.git\modules`; fixed.)
- [x] 2.1 `Version` 0.27.0-preview.11 and a Fixed line in `CHANGELOG.md` ending with the pull request number. (0.27.0-preview.11, #462.)
- [x] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests. (all passed.)
- [x] 2.3 Archive the change and tick step 9 in `openspec\implementation-plan.md`. (archived in #462.)
