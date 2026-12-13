# Tasks

**Implement with:** Sonnet 5.5 at medium effort: one PowerShell selection with its Pester tests and a page size in one adapter; no threading or file system.

## 1. The in-app rule

- [x] 1.1 Guard: `UpdateCheckRuleShould.ChooseTheHighestPreviewWhateverTheOrder`: `UpdateCheckRule.Newest(["0.27.0-preview.9", "0.27.0-preview.3", "0.27.0-preview.15", "0.27.0-preview.10", "0.26.0"], UpdateChannel.Preview)` is `0.27.0-preview.15`. Verify: it passes at once (the rule already uses `Max`); note that it guards rather than drives. Commit. (passed at once: 25 passed; it guards.)

## 2. The adapter's page

- [x] 2.1 Red: `GitHubReleaseVersionsShould.ListEveryReleaseThatIsNotADraftOnThePreviewChannel` expects `releases?per_page=100`. Verify: it fails on the URI. Commit. (failed: per_page=30 asked.)
- [x] 2.2 Green: `GitHubReleaseVersions` asks `releases?per_page=100` on the preview channel, and its summary says it reads GitHub's largest page. Verify: `dotnet test test\Source191.Cader.Infrastructure.Tests -c Debug --filter GitHubReleaseVersions` passes. Commit. (21 passed.)

## 3. The install script

- [x] 3.1 Red: in `test\Scripts\Install.Tests.ps1`, `Describe 'Compare-CaderReleaseVersion'` with cases: `0.27.0-preview.15` above `v0.27.0-preview.9`, `0.27.0` above `0.27.0-preview.15`, `0.10.0` above `0.9.0`, `1.0.0-rc.1` above `1.0.0-2` (text above number), `1.0.0-alpha.1` above `1.0.0-alpha`, `1.0.0-beta` above `1.0.0-alpha.9`, equal for `v0.22.0+abc` and `0.22.0`. Verify: they fail because the function does not exist. Commit. (7 failed: not recognised; `beta` above `alpha.9` added.)
- [x] 3.2 Green: add `Compare-CaderReleaseVersion -Left -Right` (design: Semantic Versioning 2.0 precedence, `[version]` for the core). Verify: `Invoke-Pester test\Scripts` passes. Commit. (7 passed; `ConvertTo-CaderReleaseVersion` reads a tag and `Compare-CaderIdentifier` ranks one identifier.)
- [x] 3.3 Red: `Get-CaderRelease` cases: `It 'takes the highest version that is not a draft with -Prerelease'`, fed the 13 December order (`v0.27.0-preview.9`, `v0.27.0-preview.3`, a draft `v0.27.0-preview.16`, `v0.27.0-preview.15`, `v0.27.0-preview.10`, `v0.26.0`), expecting `v0.27.0-preview.15` and `releases?per_page=100`; `It 'skips a tag that is not a version'` (`nightly` first); `It 'says GitHub lists no release when none is readable'`. Replace the old `takes the first release that is not a draft` case. Verify: the first fails on preview.9. Commit. (3 failed: preview.9, nightly, no throw.)
- [x] 3.4 Green: `Get-CaderRelease -Prerelease` asks `releases?per_page=100` and keeps the highest readable non-draft release in one pass; the comment above it says GitHub's order is not version order. Verify: `Invoke-Pester test\Scripts` passes, `install.ps1 under Windows PowerShell 5.1` included, and the script stays ASCII. Commit. (234 passed; the choice also checked by hand under 5.1.26100; ASCII.)

## 4. Release and checks

- [x] 4.1 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` to the next preview (`.github\scripts\Step-Version.ps1`; 0.27.0-preview.17 if #476 has taken .16) and add a Fixed line under Unreleased in `CHANGELOG.md`: the preview install and update take the newest preview, not the first GitHub lists, ending with the pull request number. Verify: `.github\scripts\Assert-ChangelogUpdated.ps1 -Base origin/main -Head HEAD` passes. Commit. (0.27.0-preview.18, as #484 took .17; the line ends with #486.)
- [x] 4.2 `.claude\rules\updating.md` and `installing.md`: `releases?per_page=100` and the highest version wherever they name the preview list. Verify: `.github\scripts\Assert-ClaudeContextBudget.ps1 -Root .` passes. Commit. (only `updating.md` named the page; `installing.md` gains a Previews bullet and `docs\verified-facts\installing.md` the evidence; budget passes.)
- [x] 4.3 Run `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts` and `openspec validate pick-newest-prerelease --strict`. Verify: all pass. (5437 passed, 10 skipped; 234 Pester; format, budget, changelog and validation clean.)
- [ ] 4.4 Owner check: once the preview is released, run its `install.ps1` with `-Prerelease` (`releases/download/v<version>/install.ps1`, Cader closed). Verify: it installs that preview, not an older one; then `U` on a later preview installs the newest. (owed: listed in the pull request.)

## 5. After review

- [x] 5.1 Red: `Describe 'ConvertTo-CaderReleaseVersion'`: the tags `ReleaseVersion.TryParse` refuses (`v0.27.0-01`, `v01.2.3`, `nightly`, `v1.2`, `v1.2.3.4`, `v1.2.3-`, `v1.2.3-alpha..1`, `v-1.2.3`, `v1. 2.3`) read as nothing, and a zero and a hyphened identifier read. Verify: the leading zeros and the empty identifier fail. Commit. (3 failed: the regular expression took them.)
- [x] 5.2 Green: read a tag as `ReleaseVersion.TryParse` does, with no regular expression: `Split` on `+`, the first `-` and `.`, `[int]::TryParse` with `NumberStyles.None` and no leading zero for the three numbers, and each identifier not empty, a numeric one with no leading zero; `Compare-CaderIdentifier` tells a number by `Test-CaderDigits`. Verify: `Invoke-Pester test\Scripts` passes and 5.1 picks the same release. Commit. (244 passed; 5.1 skips `v01.0.0` and picks preview.15.)

## Workflow follow-up

- Archive the change in the pull request that completes it.
