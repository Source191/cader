# Tasks

**Implement with:** Opus 5.5 at medium effort.

- [x] 1.1 Red: `ClaudeCliShould.AnswerLoggedOutWhenAuthStatusExitsOneSayingSo`, with `AnswerNotReadWhenAuthStatusExitsOneWithoutSayingLoggedOut` as its guard. Green: read exit 1's logged-out JSON. (confirmed: `NotRead`; fixed; the guard passed before and after.)
- [x] 1.2 Red: `GitHubPullRequestsShould.LeaveOutAPullRequestFromAFork`. Green: ask for `isCrossRepository` and leave a fork's row out. (confirmed; fixed.)
- [x] 1.3 Red: `PullRequestCatalogueShould.AnswerNoPullRequestForAnUnsafeAzureBranchMissingFromAShortListing`. Green: the short-listing arm first. (confirmed: `BranchNotGivenToAz`; fixed.)
- [x] 1.4 Red: `PullRequestCatalogueShould.LookUpAFailedBranchAgainAfterThreeMinutes`. Green: `BranchAnswer.Kept`. (confirmed: no second lookup; fixed with three minutes, the owner to confirm.)
- [x] 2.1 `Version` 0.27.0-preview.10 and a Fixed line in `CHANGELOG.md` ending with the pull request number. (0.27.0-preview.10, #461.)
- [x] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests. (all passed.)
- [x] 2.3 Archive the change and tick step 8 in `openspec\implementation-plan.md`. (archived in #461.)
