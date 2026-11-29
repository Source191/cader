# Tasks

**Implement with:** Opus 5.5 at high effort: a per-repository cache whose correctness rests on file-system change events, ordering across overlapping scans and the existing "a scan's rows never replace a later scan's" rule; a missed invalidation shows stale rows, so the invalidation rules need careful, adversarial tests.

Each task is red, green, refactor, with a commit per step. Inventory facts use the existing fixtures, `FakeTimeProvider` and a runner that records which repository each read ran in; change facts use `FakeFolderChanges`.

## 1. Change kinds per repository

- [x] 1.1 `ChangeFilterShould.MarkAReferenceChangeStaleOnly` (`refs\heads\fix-123`, `packed-refs`, `FETCH_HEAD`: stale, no refresh) and `KeepWorktreeRecordsAndHeadAsARescan`; `ChangeFilter` answers a closed `ChangeEffect` (`None`, `StaleOnly`, `Rescan`) per change. Verify the existing `ChangeFilterShould` facts hold as `Rescan` or `None`. Commit. Done as `ChangeFilter.EffectOf`; `config` and a worktree's `locked` and `gitdir` are stale only too (design 2), and lock files and `packed-refs.new` none.
- [x] 1.2 `ChangeWatchesShould.ReportTheRepositoryOfAGitFolderChange` (the watch's folder's parent) and `MarkEveryRepositoryOnAnOverflow`, through a `StaleRepositories` holder (`Application`, take-and-clear behind a `Lock`). Commit. Done with numbered marks and stamps rather than take-and-clear (design 2), with `StaleRepositoriesShould` for their order, and facts that a rescan change marks too, an index or root change marks nothing and a Claude folder's overflow marks no repository.

## 2. Layout cache

- [x] 2.1 `WorktreeInventoryRepositoriesShould.ReuseAnUnchangedRepositorysLayout` (second scan: no `worktree list` or `for-each-ref` in it) and `StillReadEachLiveWorktreesCounts`. Commit.
- [x] 2.2 `WorktreeInventoryRepositoriesShould.ReadAStaleRepositoryAgain`, `ReadALayoutFiveMinutesOldAgain` and `ReadEveryRepositoryWhenAllAreMarked`. Commit. Also `ReadAgainARepositoryWhoseBranchListingFailed` and `ReadAgainARepositoryWhoseWorktreeListingFailed`: a failed read is never kept.
- [x] 2.3 `WorktreeInventoryLeftoversShould.JudgeOrphansAlikeFromCachedAndFreshLayouts` and `DropARepositoryWhoseFolderWentAndItsCacheEntry`. Commit. `JudgeOrphansAlikeFromCachedAndFreshLayouts` passed on arrival (orphans stay a disc read every scan, design 1) and was committed as a pin-down; also `ReadARepositoryAgainWhenAWorktreesGitFileGoes` for the disc check (design 2).
- [x] 2.4 `WorktreeInventoryRepositoriesShould.KeepAChangeHeardDuringAScanForTheNext`. Commit. Passed on arrival, since marks are never taken away (design 2), and was committed as a pin-down with `KeepTheLaterScansLayoutWhenAnEarlierScanEndsLast` (design 3), which fails when a later layout may be replaced.
- [x] 2.5 `GitCliIntegrationShould.MarkTheRepositoryForEveryCommandARowDependsOn`: in `TemporaryGitRoot`, run worktree add, remove and prune, switch, commit, fetch from a local remote, branch create and delete, and rebase, and assert each writes a file `ChangeFilter` answers `StaleOnly` or `Rescan` for (via a real `FolderChanges` watch). Record the list with git's version in `.claude\rules\windows-processes.md` (the evidence in `docs\verified-facts\windows-processes.md`). Commit. Run in `GitCliIntegrationShould`'s own temporary root with a bare local origin, adding an upstream set, worktree lock and unlock, pack-refs and origin's prune; with `LeaveTheRepositoryUnmarkedByTheScansOwnReads`. Both passed on arrival (the filter came in 1.1) and were committed as a pin-down; the evidence is from a throwaway console probe of git 2.56.1. `Eventually` is shared with `FolderChangesShould`.

## 3. Merged counts

- [x] 3.1 `GitBranchListingShould.ReadEachTipsCommit` (`%(objectname)`) and `WorktreeInventoryBranchesShould.CountCommitsAfterAMergedHeadOncePerTipAndHead`. Commit. Done without `%(objectname)` (design 4): the count is kept with the layout by revision and head, as `CountCommitsAfterAMergedHeadOnceWhileItsRepositoryIsUnchanged`, with `CountCommitsAfterAMergedHeadAgainOnceItsRepositoryIsMarked` committed first as a pin-down; `GitBranchListing` is unchanged.

## 4. Console

- [x] 4.1 `ConsoleLoadsShould.MarkEveryRepositoryForF5AndAnActionsReload`: the loads take a "full" flag the screen passes for F5 and `TableBody`'s reload after an effect; `ConsoleScreen.RefreshShown` and the reload pass it. Verify with the headless smoke check (`dotnet run -- smoke <exe> <worktree-folder>` from `tools\HeadlessTerminal`, exit 0). Commit. The flag is `LoadScope` (`WhatChanged`, `Everything`), taken by every tab's load in `TableBody`; `Everything` runs `WorktreeInventory.ScanEveryRepositoryAsync`. The smoke check was not run here (the stack's agents do not run it locally; deferred to the owner's run of the finished stack).

## 5. Release

- [x] 5.1 `.claude\rules\console-refreshing.md`: the two tiers, the stale causes and the five-minute safety net. Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` one preview step above the previous step of the implementation plan and add a CHANGELOG `Unreleased` entry under Changed (the Worktrees tab rescans in a fraction of the time, re-reading only the repositories that changed). The worktrees scan count and git runs per hour before and after come from the owner's timing run at the implementation plan's checkpoint C, not from this pull request. Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate rescan-only-what-changed`. Commit. Released as 0.22.0-preview.68; the before-and-after counts are deferred to the owner's timing run.

## Workflow follow-up

- Archive the change in the pull request that completes it.
