# Tasks

**Implement with:** Opus 5.5 at high effort: deletion rules, where a wrong fix loses data.

Each possible bug is confirmed red first; a row whose test passes against the current code is dropped and noted here.

## 1. Domain

- [ ] 1.1 Red: `WorktreeHealthShould.StayLockedWhenALockedWorktreesFolderIsGone`, a Theory over a locked registration whose folder is gone and one whose `.git` file is gone. Green: `WorktreeHealth` reads the lock first.

## 2. Test doubles

- [ ] 2.1 Red: `FakeFoldersShould.AnswerNotEmptyForAMissingOrRefusedFolder`. Green: `FakeFolders.IsEmpty` answers false for a folder it does not hold or refuses, as `Folders` does.

## 3. Application

- [ ] 3.1 Red: `RemoveWorktreeHandlerShould.ReportTheDeletedFolderWhenThePruneFails`. Green: `WorktreeRemover` answers `DeletedFolder` when the prune throws `GitException`.
- [ ] 3.2 Red: `DeleteSessionHandlerShould.KeepTheWorktreeWhileAnotherSessionRunsInIt`. Green: `DeleteSessionHandler` lists the sessions after `claude rm` and marks the row with `WorktreeInventory.WithSessions`, leaving out the deleted session; `SessionTestData.Processes` answers `claude agents` with an empty listing.
- [ ] 3.3 Red: `DeleteSessionHandlerShould.KeepTheWorktreeWhenTheSessionsCannotBeListed`. Green: `RemovalReason.SessionsNotListed`, its words in `Wording.Describe`.
- [ ] 3.4 `DeleteSessionHandlerShould.RemoveTheWorktreeWhenOnlyAStoppedSessionIsLeftInIt`, guarding the stopped-session scenario.
- [ ] 3.5 Red: `WorktreesViewShould.RefuseAForcedRemovalOnceTheRowShowsALiveSession`. Green: `WorktreesView.Force` judges the row the list holds now.

## 4. Infrastructure

- [ ] 4.1 Red: `WorktreeInventoryShould.RefuseToTreatALiveWorktreeUnderClaudeWorktreesAsAnOrphan` (a worktree of a repository outside the roots under `.claude\worktrees` is elsewhere). Green: `WorktreeInventory` sets aside a `.claude\worktrees` folder whose gitdir exists and judges it after every repository is merged.
- [ ] 4.2 Red: `WorktreeInventoryShould.ListAWorktreeOfALaterRepositoryUnderClaudeWorktreesOnce`. Green if 4.1's fix covers it.
- [ ] 4.3 `WorktreeInventoryShould.ReportACopiedWorktreeFolderUnderClaudeWorktreesAsAnOrphan`, guarding the copy case.
- [ ] 4.4 `FolderDeletionShould.DeleteAFolderThatIsACloudPlaceholder`: unverified, as no test can make a placeholder; no code change, owner check in the pull request.

## 5. Release and checks

- [ ] 5.1 `Version` 0.27.0-preview.3 and a Fixed line in `CHANGELOG.md` ending with the pull request number.
- [ ] 5.2 `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts`, `Assert-ClaudeContextBudget.ps1`, `openspec validate --changes --strict`, `/review-test-quality` on the touched tests.
- [ ] 5.3 Archive the change and tick step 1 in `openspec\implementation-plan.md`.
