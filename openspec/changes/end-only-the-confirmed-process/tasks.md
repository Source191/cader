# Tasks

**Implement with:** Opus 5.5 at high effort: processes and secrets.

Each possible bug is confirmed red first; a row whose test passes against the current code is dropped and noted here.

## 1. Processes

- [x] 1.1 Red: `ProcessRegistryIntegrationShould.LeaveAProcessWhoseStartTimeDiffersFromTheConfirmedOneRunning`. Green: `Terminate` and `EndCleanly` check the start time through the ending handle. (confirmed: the waiter was ended; fixed.)

## 2. `.worktreeinclude`

- [x] 2.1 Red: `WorktreeIncludeCopierShould.LeaveOutAFileANegatedPatternExcludes`. Green: `!` lines become excludes. (confirmed: both excluded files were copied; fixed.)
- [x] 2.2 Red: `WorktreeIncludeCopierShould.WriteNothingThroughALinkThatLeavesTheWorktree`. Green: a file under a linked folder is left out. (confirmed: the file was written into the junction's target; fixed.)

## 3. A child's environment

- [x] 3.1 Red: `InheritedEnvironmentShould.KeepClaudeCodeSettingsAUserSetsOnPurpose`. Green: `ShouldDrop` takes the value and the account's own, and `ProcessRunner` passes them. (confirmed by the new signature's stub; fixed. `ShouldDrop` takes the account's value as a function answering empty for unset, as Windows holds no empty variable and `NullFreeModelsShould` keeps Domain free of nullables.)

## 4. Custom editor

- [x] 4.1 Red: `EditorChoiceShould.RefuseABatchFileWithATrailingDot`. Green: trailing dots and spaces trimmed before the extension is read. (confirmed on Windows too: `edit.cmd.` started cmd.exe, which ran `whoami` from a folder argument; fixed, and recorded in `windows-processes.md` with evidence in `docs\verified-facts\windows.md`.)

## 5. Release and checks

- [x] 5.1 `Version` 0.27.0-preview.6 and a Fixed line in `CHANGELOG.md` ending with the pull request number. (0.27.0-preview.6, #457.)
- [x] 5.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests. (all passed.)
- [x] 5.3 Archive the change and tick step 4 in `openspec\implementation-plan.md`. (archived in #457.)
