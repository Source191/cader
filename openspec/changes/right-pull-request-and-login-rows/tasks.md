# Tasks

**Implement with:** Opus 5.5 at medium effort.

- [ ] 1.1 Red: `ClaudeCliShould.AnswerLoggedOutWhenAuthStatusExitsOneSayingSo`, with `AnswerNotReadWhenAuthStatusExitsOneWithoutSayingLoggedOut` as its guard. Green: read exit 1's logged-out JSON.
- [ ] 1.2 Red: `GitHubPullRequestsShould.LeaveOutAPullRequestFromAFork`. Green: ask for `isCrossRepository` and leave a fork's row out.
- [ ] 1.3 Red: `PullRequestCatalogueShould.AnswerNoPullRequestForAnUnsafeAzureBranchMissingFromAShortListing`. Green: the short-listing arm first.
- [ ] 1.4 Red: `PullRequestCatalogueShould.LookUpAFailedBranchAgainAfterThreeMinutes`. Green: `BranchAnswer.Kept`.
- [ ] 2.1 `Version` 0.27.0-preview.10 and a Fixed line in `CHANGELOG.md` ending with the pull request number.
- [ ] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests.
- [ ] 2.3 Archive the change and tick step 8 in `openspec\implementation-plan.md`.
