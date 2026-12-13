# Tasks

**Implement with:** Sonnet 5.5 at medium effort: a state-file member read for old files, a record change across tests and one wording rule; no threading or security.

## 1. The row's name

- [x] 1.1 Red: in `WordingOfConfigShould`, the account rows' theory expects `work` for the label `work`, and a new case expects `Account 1` for the label `1` and `1a` for `1a`. Verify: the `work` cases fail on `Account work`. Commit.
- [x] 1.2 Green: `Wording.ConfigSetting`'s account arm reads the label alone, or `Account` and the label when every character is an ASCII digit (`char.IsAsciiDigit`). Verify: `WordingOfConfigShould` passes. Commit.

## 2. After review: renamed, not digits

The owner asked for the prefix to follow whether the label was renamed, not what it holds, so 1.1 and 1.2's digit rule gives way to a record of the rename.

- [x] 2.1 `KnownAccount` gains `bool Renamed` after `Label`; every construction passes it (tests, `tools\ReadmeScene`), `AccountCatalogue` passes false for a new account and sets true on a rename. Red first: `AccountCatalogueShould` expects a new account not renamed and a renamed one renamed (an unchanged label leaves it as it was). Verify: `dotnet build -c Debug`, `AccountCatalogueShould` passes. Commit.
- [x] 2.2 `JsonFileStore`'s `AccountEntry` gains `bool? Renamed = null`, written always; read as itself, or, when absent, true unless the label is only digits. Red first: `JsonFileStoreShould` round-trips both values and reads an entry with no `renamed` labelled `Home` as renamed and `2` as not. Verify: those facts pass. Commit.
- [x] 2.3 `Wording.ConfigSetting`'s account arm reads `Renamed`, not the digits: `WordingOfConfigShould`'s cases become a renamed `work`, a numbered `1` (`Account 1`) and a renamed `7` (`7`). Red, then green. Commit.
- [x] 2.4 `ConfigViewShould.FindOnlyANumberedAccountByTheWordAccount`: a filter for Account finds the numbered account and not the renamed one, shown to fail with the old wording. Verify: `dotnet test test\Source191.Cader.Core.Tests -c Debug` passes. Commit.
- [ ] 2.5 The user guide's Accounts section: a numbered account's row reads Account and its number until renamed, then the label alone. Commit.

## 3. Release and checks

- [ ] 3.1 Raise `Version` to the next preview (`.github\scripts\Step-Version.ps1`) and add a Changed line under Unreleased in `CHANGELOG.md`: the Config tab shows a renamed account by its label alone, ending with the pull request number. Verify: `.github\scripts\Assert-ChangelogUpdated.ps1 -Base origin/main -Head HEAD` passes. Commit.
- [ ] 3.2 Run `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts` and `openspec validate account-row-labels --strict`. Verify: all pass.

## Workflow follow-up

- Archive the change in the pull request that completes it.
