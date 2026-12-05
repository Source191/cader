# Tasks

**Implement with:** Opus 5.5 at high effort: file replacement, where a wrong fix loses data.

Each possible bug is confirmed red first; a row whose test passes against the current code is dropped and noted here.

## 1. The settings file

- [ ] 1.1 Red: `JsonFileStoreShould.RefuseToWriteOverAConfigItCannotRead`, a Theory over a corrupt file, a number where a name belongs and a file the user may not read, asserting the bytes are unchanged and the message. Green: `WriteConfigAsync` reads the file again first and throws `IOException` when it exists and does not read.
- [ ] 1.2 `JsonFileStoreShould.WriteAConfigWhenThereIsNone`, guarding the missing-file case if no existing fact does.

## 2. Accounts

- [ ] 2.1 Red: `JsonFileStoreShould.KeepTheOtherAccountsWhenOneEntryLacksAMember`, a Theory over an entry missing a member, holding `null` for one, and `null` itself. Green: entries read one by one.

## 3. Forgetting a record

- [ ] 3.1 Red: `JsonFileStoreShould.ForgetARecordWhoseFileIsReadOnlyWithoutThrowing`. Green: `TryDelete` clears read-only and deletes, and leaves a file it still cannot delete.

## 4. Claude Code's settings

- [ ] 4.1 Red: `ClaudeSettingsShould.LeaveNoTemporaryFileWhenTheMoveIsRefused`. Green: the temporary file is deleted when the move throws.

## 5. Windows Terminal's settings

- [ ] 5.1 `TerminalSettingsShould.LeaveASettingsFileWhenTheReplaceStopsHalfWay`: unverified, as no test made `File.Replace` stop half-way (`design.md`); no code change, owner note in the pull request.

## 6. Release and checks

- [ ] 6.1 `Version` 0.27.0-preview.4 and a Fixed line in `CHANGELOG.md` ending with the pull request number.
- [ ] 6.2 `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts`, `Assert-ClaudeContextBudget.ps1`, `openspec validate --changes --strict`, `/review-test-quality` on the touched tests.
- [ ] 6.3 Archive the change and tick step 2 in `openspec\implementation-plan.md`.
