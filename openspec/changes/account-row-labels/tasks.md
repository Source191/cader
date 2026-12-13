# Tasks

**Implement with:** Sonnet 5.5 at low effort: one wording rule and its tests; no threading, files or security.

## 1. The row's name

- [x] 1.1 Red: in `WordingOfConfigShould`, the account rows' theory expects `work` for the label `work`, and a new case expects `Account 1` for the label `1` and `1a` for `1a`. Verify: the `work` cases fail on `Account work`. Commit.
- [ ] 1.2 Green: `Wording.ConfigSetting`'s account arm reads the label alone, or `Account` and the label when every character is an ASCII digit (`char.IsAsciiDigit`). Verify: `WordingOfConfigShould` passes. Commit.
- [ ] 1.3 `ConfigViewShould.FindAnAccountByLabelEmailOrOrganisation` keeps `Account 1` for its numbered account and gains a case for a named one found by its label alone; check `ConfigViewShould` and the Tui tests for any other `Account <label>` they expect. Verify: `dotnet test test\Source191.Cader.Core.Tests -c Debug` passes. Commit.

## 2. Release and checks

- [ ] 2.1 Raise `Version` to the next preview (`.github\scripts\Step-Version.ps1`) and add a Changed line under Unreleased in `CHANGELOG.md`: the Config tab shows a renamed account by its label alone, ending with the pull request number. Verify: `.github\scripts\Assert-ChangelogUpdated.ps1 -Base origin/main -Head HEAD` passes. Commit.
- [ ] 2.2 Run `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate account-row-labels --strict`. Verify: all pass.

## Workflow follow-up

- Archive the change in the pull request that completes it.
