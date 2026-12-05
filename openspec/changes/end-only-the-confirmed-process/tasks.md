# Tasks

**Implement with:** Opus 5.5 at high effort: processes and secrets.

Each possible bug is confirmed red first; a row whose test passes against the current code is dropped and noted here.

## 1. Processes

- [ ] 1.1 Red: `ProcessRegistryIntegrationShould.LeaveAProcessWhoseStartTimeDiffersFromTheConfirmedOneRunning`. Green: `Terminate` and `EndCleanly` check the start time through the ending handle.

## 2. `.worktreeinclude`

- [ ] 2.1 Red: `WorktreeIncludeCopierShould.LeaveOutAFileANegatedPatternExcludes`. Green: `!` lines become excludes.
- [ ] 2.2 Red: `WorktreeIncludeCopierShould.WriteNothingThroughALinkThatLeavesTheWorktree`. Green: a file under a linked folder is left out.

## 3. A child's environment

- [ ] 3.1 Red: `InheritedEnvironmentShould.KeepClaudeCodeSettingsAUserSetsOnPurpose`. Green: `ShouldDrop` takes the value and the account's own, and `ProcessRunner` passes them.

## 4. Custom editor

- [ ] 4.1 Red: `EditorChoiceShould.RefuseABatchFileWithATrailingDot`. Green: trailing dots and spaces trimmed before the extension is read.

## 5. Release and checks

- [ ] 5.1 `Version` 0.27.0-preview.6 and a Fixed line in `CHANGELOG.md` ending with the pull request number.
- [ ] 5.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests.
- [ ] 5.3 Archive the change and tick step 4 in `openspec\implementation-plan.md`.
