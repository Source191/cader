# Tasks

**Implement with:** Opus 5.5 at medium effort: it reworks `PullRequestCatalogue`'s keying and windows over the existing lookup pattern (lazy shared lookups, four slots) and changes two adapters' arguments, with sociable catalogue tests and the adapters' existing facts; no new threading model.

Each task is red, green, refactor, with a commit per step. Catalogue facts use `FakePullRequests` and `FakeTimeProvider`; adapter facts use `FakeProcessRunner` and never reach a host.

## 1. Adapters

- [x] 1.1 `GitHubPullRequestsShould.ListARepositorysLatestHundred` (the arguments: `--repo`, `--state all`, `--limit 100`, the same `--json` fields, no `--head`) and `ReadEachRowsBranch`; the shared row parsing stays as today. Commit. (Also a missing-gh fact; the 100 is `IPullRequests.RepositoryListingSize`.)
- [x] 1.2 `AzureDevOpsPullRequestsShould.ListARepositorysLatestHundred` (`--status all --top 100`, no `--source-branch`) and `GiveNoBranchToAzForARepositoryListing`. Commit. (Also a missing-az fact.)
- [x] 1.3 `IPullRequests.ListRepositoryAsync` routed by host in `PullRequestHosts`; `FakePullRequests` answers it. Verify the adapters' existing branch facts still pass. Commit. (The fake lists the latest 100 by creation, as a host does, and records listings apart as `Listings`.)

## 2. Catalogue

- [x] 2.1 `PullRequestCatalogueShould.LookUpARepositoryOnceForSeveralBranches` and `FindEachBranchInItsRepositorysAnswer`. Commit. (`AskForOneBranchAtATime` replaced; the enricher's and inventory's lookup facts now check the listing per repository and each branch's reflog read.)
- [x] 2.2 `PullRequestCatalogueShould.AnswerNoneForABranchMissingFromAShortListing` and `AnswerLookingBeforeTheRepositorysFirstAnswer`. Commit. (Both held by 2.1's code, so one facts commit.)
- [x] 2.3 `PullRequestCatalogueShould.LookUpABranchMissingFromAFullListing` and `KeepThatBranchAnswerFifteenMinutes`. Commit. (A branch whose own lookup is running answers Looking.)
- [x] 2.4 `PullRequestCatalogueShould.KeepAnUnavailableRepositoryAnswerThreeMinutes`, `ReadTheOriginOncePerRepositoryLookup` and `RunAtMostFourLookupsAtOnce` (twelve repositories). Commit. (Held by 2.1 and 2.3's code, so one facts commit; the twelve repositories moved into 2.1's red commit, as twelve branches of one repository became one lookup.)
- [x] 2.5 `PullRequestCatalogueShould.MatchAnUnsafeAzureBranchFromTheListingOnly`: a branch failing `BatchFileArgument.IsSafe` is never looked up on its own and takes a pull request from the repository's answer. Commit. (Missing from the listing, it answers `BranchNotGivenToAz`.)
- [x] 2.6 `PullRequestCatalogueShould.ReadEachBranchsCreationWithItsRepositorysLookup`: each on-screen branch's reflog creation time is read with its repository's lookup and reaches `ForBranch` (design 3); `ignore-reused-branch-pull-requests`' catalogue facts still pass. Commit. (Also a branch first shown while its repository's answer is fresh; the three step 4 facts pass unchanged.)
- [x] 2.7 `.claude\rules\security.md`, Programs and arguments: the repository listing gives az no branch. Commit. (Also `docs\performance-monitoring.md`.)

## 3. Release

- [x] 3.1 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` one preview step above the previous step of the implementation plan and add a CHANGELOG `Unreleased` entry under Changed (pull requests looked up per repository; far fewer gh and az runs). The pull-request refresh and `az repos pr list` counts before and after come from the owner's timing run at the implementation plan's checkpoint B, not from this pull request. Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate pull-requests-per-repository`. Commit. (0.22.0-preview.64; the counts are deferred to checkpoint B.)

## Workflow follow-up

- Archive the change in the pull request that completes it.
