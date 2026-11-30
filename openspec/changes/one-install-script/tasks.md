# Tasks

**Implement with:** Opus 5.5 at high effort. Step 1 of `openspec\implementation-plan.md`; compact only where it says. Each task is red, green, refactor, with a commit per step. Nothing reaches the network, the real `%LOCALAPPDATA%`, the PATH, winget or a real `cader`.

## 1. One script

- [x] 1.1 `Uninstall.Tests.ps1` dot-sources `install.ps1` and every existing fact passes over the merged functions; the nine repeated functions appear once. Verify: `Invoke-Pester test\Scripts\Uninstall.Tests.ps1`.
- [x] 1.2 Parameter sets: through `& ([scriptblock]::Create(...))`, `-Uninstall` uninstalls, `-Uninstall -RemoveSettings` removes settings, and `-Uninstall -Prerelease`, `-Uninstall -SkipPrerequisites` and `-RemoveSettings` alone fail with nothing changed. Verify: the new facts in `Uninstall.Tests.ps1`.
- [x] 1.3 The Windows PowerShell 5.1 harness uninstalls what it installed. Verify: `Install-Under51.ps1`'s fact.

## 2. The fixes

- [ ] 2.1 `claude-version.json` and its left-over `.tmp` are removed with the settings; `SourceConventionsShould.RemoveEveryStateFileOnUninstall` fails for a `JsonFileStore` file or folder the script does not name. Verify: both tests, red first.
- [ ] 2.2 `Install.Tests.ps1`: a release asset with no digest, or one that is not `sha256:` and 64 hex digits, changes nothing and says why. Verify: red first.
- [ ] 2.3 `DocumentedMinimumShould` reads `install.ps1`'s comparison, its prerequisite name and its help. Verify: changing one of the three locally fails it.
- [ ] 2.4 The version parameters of `New-FixtureRelease`, `New-FixtureInstall` and `Invoke-Compress` are mandatory and every call states one. Verify: `Invoke-Pester test\Scripts`.

## 3. Multi-line text

- [ ] 3.1 `install.ps1`'s multi-line messages are here-strings, ASCII and the same on both editions. Verify: the output facts pass unchanged and `Select-String -Pattern '[^\x00-\x7F]' install.ps1` finds nothing.
- [ ] 3.2 `Format-MutationComment.ps1`, `Compare-MutationReports.ps1` and the issue body in `claude-contract.yml` build their Markdown with here-strings. Verify: their tests compare the whole text as before.

## 4. Shipping and documentation

- [ ] 4.1 `Compress-WingetBuild.ps1`, the csproj and `pipeline.yml` ship and attest `install.ps1` alone. Verify: `Compress-WingetBuild.Tests.ps1`; `git grep uninstall.ps1 -- ':!openspec/changes/archive' ':!CHANGELOG.md'` finds nothing.
- [ ] 4.2 README, user guide, MAINTAINING and `installing.md` give the new uninstall one-liner; `CLAUDE.md`'s list names one script. Verify: `Assert-ClaudeContextBudget.ps1 -Root .`.
- [ ] 4.3 `Version` and the CHANGELOG line. Verify: every check in `openspec\implementation-plan.md`, Rules.

## Owner checks

- On a clean account, the install and the uninstall one-liner in Windows PowerShell 5.1 and PowerShell 7.

## Workflow follow-up

- Archive the change in its pull request and tick step 1.
