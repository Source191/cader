# Tasks

**Implement with:** Opus 5.5 at high effort: deletion rules, where a wrong fix loses data.

Each possible bug is confirmed red first; a row whose test passes against the current code is dropped and noted here.

## 1. Domain

- [x] 1.1 Red: `WorktreeHealthShould.StayLockedWhenALockedWorktreesFolderOrGitFileIsGone`, a Theory over a locked registration whose folder is gone and one whose `.git` file is gone. Green: `WorktreeHealth` reads the lock first. (confirmed: all three cases read broken; fixed.)

## 2. Test doubles

- [x] 2.1 Red: `FakeFoldersShould.AnswerNotEmptyForAMissingOrRefusedFolder`. Green: `FakeFolders.IsEmpty` answers false for a folder it does not hold or refuses, as `Folders` does. (confirmed: it threw `DirectoryNotFoundException` and `UnauthorizedAccessException`; fixed, and `ThrowForAnUndeclaredFolder` no longer pins the throw.)

## 3. Application

- [x] 3.1 Red: `RemoveWorktreeHandlerShould.ReportTheDeletedFolderWhenThePruneFails`. Green: `WorktreeRemover` answers `DeletedFolder` when the prune throws `GitException`. (confirmed: the `GitException` escaped; fixed.)
- [x] 3.2 Red: `DeleteSessionHandlerShould.KeepTheWorktreeWhileAnotherSessionRunsInIt`. Green: `DeleteSessionHandler` lists the sessions after `claude rm` and marks the row with `WorktreeInventory.WithSessions`, leaving out the deleted session; `SessionTestData.Processes` answers `claude agents` with an empty listing. (confirmed: the worktree and branch were removed; fixed. Two facts that pinned claude being run once now pin the rm, then the listing.)
- [x] 3.3 Red: `DeleteSessionHandlerShould.KeepTheWorktreeWhenTheSessionsCannotBeListed`. Green: `RemovalReason.SessionsNotListed`, its words in `Wording.Describe`. (written with 3.2's green, so it passed at once; it fails with the catch removed. A Theory over claude failing and output that is not the listing, plus the wording fact.)
- [x] 3.4 `DeleteSessionHandlerShould.RemoveTheWorktreeWhenOnlyAStoppedSessionIsLeftInIt`, guarding the stopped-session scenario. (passed, as a guard.)
- [x] 3.5 Red: `WorktreesViewShould.RefuseAForcedRemovalOnceTheRowShowsALiveSession`. Green: `WorktreesView.Force` judges the row the list holds now. (confirmed: the removal went ahead; fixed.)

## 4. Infrastructure

- [x] 4.1 Red: `WorktreeInventoryShould.RefuseToTreatALiveWorktreeUnderClaudeWorktreesAsAnOrphan` (a worktree of a repository outside the roots under `.claude\worktrees` is elsewhere). Green: `WorktreeInventory` sets aside a `.claude\worktrees` folder whose gitdir exists and judges it after every repository is merged. (confirmed: it read orphan; fixed.)
- [x] 4.2 Red: `WorktreeInventoryShould.ListAWorktreeOfALaterRepositoryUnderClaudeWorktreesOnce`. Green if 4.1's fix covers it. (confirmed: it was listed twice, once as an orphan; 4.1's fix covers it.)
- [x] 4.3 `WorktreeInventoryShould.ReportACopiedWorktreeFolderUnderClaudeWorktreesAsAnOrphan`, guarding the copy case. (passed, as a guard.)
- [x] 4.4 `FolderDeletionShould.DeleteAFolderThatIsACloudPlaceholder`: unverified, as no test can make a placeholder; no code change, owner check in the pull request. (unverified: no test written.)

## 5. Release and checks

- [x] 5.1 `Version` 0.27.0-preview.3 and a Fixed line in `CHANGELOG.md` ending with the pull request number. (0.27.0-preview.3, #454.)
- [x] 5.2 `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts`, `Assert-ClaudeContextBudget.ps1`, `openspec validate --changes --strict`, `/review-test-quality` on the touched tests. (all passed; the review asked for a clearer name on 1.1 and two missed cases, `RemoveTheWorktreeWhenTheListingStillHoldsTheDeletedSession`, checked to fail without its filter, and `ForceTheConfirmedRowWhenTheScanNoLongerListsIt`, all added.)
- [x] 5.3 Archive the change and tick step 1 in `openspec\implementation-plan.md`. (archived in #454.)
