# Tasks

**Implement with:** Sonnet 5.5 at low effort: one wording rule and its tests; no threading, files or security.

## 1. The row's name

- [x] 1.1 Red: in `WordingOfConfigShould`, the account rows' theory expects `work` for the label `work`, and a new case expects `Account 1` for the label `1` and `1a` for `1a`. Verify: the `work` cases fail on `Account work`. Commit. (Superseded by section 3.)
- [x] 1.2 Green: `Wording.ConfigSetting`'s account arm reads the label alone, or `Account` and the label when every character is an ASCII digit (`char.IsAsciiDigit`). Verify: `WordingOfConfigShould` passes. Commit. (Superseded by section 3.)

## 2. After review: renamed, not digits

The owner asked for the prefix to follow whether the label was renamed, not what it holds.

- [x] 2.1 `KnownAccount` gains `bool Renamed`; `AccountCatalogue` sets it on a rename. (Removed in section 3.)
- [x] 2.2 `JsonFileStore` writes and reads `renamed`, an older entry read by its label. (Removed in section 3.)
- [x] 2.3 `Wording.ConfigSetting` reads `Renamed`. (Superseded by section 3.)
- [x] 2.4 `ConfigViewShould.FindOnlyANumberedAccountByTheWordAccount`. (Removed in section 3.)
- [x] 2.5 The user guide's Accounts section. (Reverted in section 3.)

## 3. After review: the label as it is

The owner chose the simpler rule: every account row shows its label as it is, as the Sessions tab does, so no rename needs recording.

- [x] 3.1 Red: `WordingOfConfigShould` expects `1` for a numbered account. Verify: it fails on `Account 1`. Commit.
- [x] 3.2 Green: `Wording.ConfigSetting`'s account arm reads the label; `ConfigViewShould.FindAnAccountByLabelEmailOrOrganisation` finds the account by `1`, and the Account filter fact goes. Verify: `dotnet test test\Source191.Cader.Core.Tests -c Debug` passes. Commit.
- [x] 3.3 Refactor: remove `Renamed`, the `renamed` member of `accounts.json`, its tests, the state-file record entry and the user guide line, back to `main`'s copies. Verify: `git diff origin/main --stat -- src test tools docs .claude` shows only `WordingOfConfig.cs`, the version, `WordingOfConfigShould` and `ConfigViewShould`. Commit.
- [x] 3.4 Specs: `config-tab` says SETTING reads the label as it is, and its rename and tooltip scenarios name a row by its label; the `session-accounts` delta goes. Verify: `openspec validate account-row-labels --strict`. Commit.

## 4. Release and checks

- [x] 4.1 Raise `Version` to the next preview (`.github\scripts\Step-Version.ps1`) and add a Changed line under Unreleased in `CHANGELOG.md`, ending with the pull request number. Verify: `.github\scripts\Assert-ChangelogUpdated.ps1 -Base origin/main -Head HEAD` passes. Commit.
- [x] 4.2 Run `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts` and `openspec validate account-row-labels --strict`. Verify: all pass. (5,440 tests and 244 Pester tests passed; format, validation and the changelog check clean.)

## Workflow follow-up

- Archive the change in the pull request that completes it.
