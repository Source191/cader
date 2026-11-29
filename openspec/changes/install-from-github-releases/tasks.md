# Tasks

**Implement with:** Opus 5.5 at high effort: two scripts that edit the user's PATH, replace a program folder and offer to install four prerequisites, run through `irm | iex` on two PowerShell editions, plus a second update source, two new update tabs (script update, move to winget) and the wording for each install kind, across the security rules for tab scripts.

Build on `main` once #395 has merged (or rebase onto it once). Each task is red, green, refactor, with a commit per step. Script tests dot-source the script and `Mock` its functions; none reaches the network, the real `%LOCALAPPDATA%` or the real PATH. C# tests use `C:\Users\me` fixtures, `FakePackageVersions` or a stub `HttpMessageHandler`, and never reach GitHub.

## 1. The install script

- [ ] 1.1 `Install.Tests.ps1`, `Install-Cader`: installs the x64 zip of a fake release (a `TestDrive` zip, `Get-CaderRelease` and `Save-CaderZip` mocked) into `<TestDrive>\Programs\Cader`, adds the folder to a mocked user PATH once, and says the version, architecture and folder. Commit.
- [ ] 1.2 `PicksArm64OnAnArmMachine`, `FallsBackToX64WhenTheReleaseHasNoArmBuild` (says it runs under emulation), `FailsWhenTheReleaseHasNoZipForTheMachine`. Commit.
- [ ] 1.3 `ReplacesAnOlderCopy` (no file of the old zip is left), `LeavesTheOldCopyWhenTheDownloadFails`, `RefusesWhenTheDigestDoesNotMatch`, `LeavesNoTemporaryFile`, `UnblocksTheZipBeforeExpanding`. Commit.
- [ ] 1.4 `RefusesWhileCaderRunsFromTheFolder` (`Get-CaderProcess` mocked; nothing downloaded), `AddsThePathEntryOnlyOnce` (an existing entry with a trailing backslash or other case counts), `KeepsUnexpandedEntries` (`%USERPROFILE%\bin` stays), `NeverCallsExit` (a failure is a terminating error). Commit.
- [ ] 1.5 `StopsInConstrainedLanguageMode` (the language mode behind a function) and `WarnsWhenAnotherCaderComesFirstOnThePath`. Commit.
- [ ] 1.6 `Get-UserPath`/`Set-UserPath` against Pester's `TestRegistry:` drive (raw read, `ExpandString` write), and the architecture read; run the 5.1 harness (`test\Scripts\fixtures\Install-Under51.ps1`, which dot-sources the script, replaces the network functions and installs a local zip) under `powershell.exe` as one fact, skipped where it is absent. Once, on the hosted `windows-11-arm` runner from an x64 pwsh, check the registry answers `ARM64`; record it with its date in `.claude\rules\windows.md` and the evidence in `docs\verified-facts\windows.md`. Commit.
- [ ] 1.7 Prerequisites, `Install.Tests.ps1` with every check, `Read-Host`, `winget` and Claude Code installer call mocked and none run: `ListsWhatIsMissingAndAsksOnce`, `InstallsEachWithWingetFromTheWingetSource` (the exact arguments for `Microsoft.WindowsTerminal`, `Microsoft.PowerShell`, `Git.Git`), `RunsClaudeCodesInstallerWhenAgreed` (in the same prompt), `SaysWhichInstallersMayAskForAnAdministrator`, `CountsAnOldClaudeCodeAsMissing`, `GoesOnAfterAFailedPrerequisite`, `PrintsWhatIsMissingWithoutWinget`, `PrintsWhatIsMissingWhenDeclined`, `AsksNothingWhenNotInteractive`, `InstallsCaderWhateverTheAnswer`, `SkipsTheCheckWithSkipPrerequisites` (through `& ([scriptblock]::Create(...)) -SkipPrerequisites` over the script's text, as the README gives it). Before writing them, check the three ids and whether `Git.Git` offers a user-scope installer with `winget show --id <id> --exact --source winget` (and `--scope user`), and record the result with its date in `.claude\rules\winget.md`. Commit.

## 2. The uninstall script

- [ ] 2.1 `Uninstall.Tests.ps1`, `Uninstall-Cader`: removes the folder and every PATH entry naming it, keeps the others raw, keeps `<TestDrive>\Cader\config.json`, and says what it removed. Commit.
- [ ] 2.2 `SaysNothingIsInstalled` (succeeds, changes nothing), `RefusesWhileCaderRuns`, `LeavesAWingetInstall` (a `<TestDrive>\Microsoft\WinGet\Packages\Source191.Cader_winget` folder stays), `SaysToRemoveTheTerminalProfilesFirst` (names `cader setup-terminal --remove`, never runs it) and `PrintsTheLineThatWouldDeleteTheSettings` (the `Remove-Item` line for `<TestDrive>\Cader`, which stays). Commit.

## 3. The scripts ship in every release

- [ ] 3.1 `Compress-WingetBuild.Tests.ps1`: a publish folder without `install.ps1` or `uninstall.ps1` fails; `Source191.Cader.csproj` copies both root scripts to the output beside `CHANGELOG.md`; `src\Source191.Cader\README.md` says why. Commit.
- [ ] 3.2 `pipeline.yml`'s release job attaches `install.ps1` and `uninstall.ps1` to the GitHub Release beside the zips and attests them as it does the zips; the job's existing checks (one zip per architecture) gain one of each script. Check on the next prerelease that both assets and their attestations are there, and that `gh attestation verify install.ps1 --repo Source191/cader` passes. Commit.

## 4. How Cader was installed

- [ ] 4.1 `InstallKindsShould`: `Script` for `C:\Users\me\AppData\Local\Programs\Cader` (any case, with or without a trailing separator), `Winget` inside `...\Microsoft\WinGet\Packages` or `C:\Program Files\WinGet\Packages`, `ByHand` for anything else, including `...\Programs\Cader-old` and `%LOCALAPPDATA%\Cader\local`. Commit.

## 5. The GitHub releases source

- [ ] 5.1 `GitHubReleaseVersionsShould` over a stub `HttpMessageHandler`: `releases/latest` with `tag_name` `v0.22.0` lists 0.22.0; a draft, a prerelease, an unreadable tag, a 404, a 403 rate limit, unreadable JSON and a timeout learn nothing; the request carries the `Cader/<version>` user agent. Commit.
- [ ] 5.2 Move `NotesAsync` into `ReleaseChangelog`, used by both adapters; `WingetPackageVersionsShould`'s notes facts pass unchanged and `GitHubReleaseVersionsShould` gains the same. Commit.
- [ ] 5.3 `UpdateSourcesShould`: `GitHubReleases` for `Script` and `ByHand`, `WingetCommunity` for `Winget`, a switch with no discard. Commit.

## 6. The update key by install kind

- [ ] 6.1 `TabScriptsShould.UpdateAScriptInstall`: the tab waits for the process, copies the installed `install.ps1` to a temporary file, runs it with the located pwsh by full path with `-NoProfile -ExecutionPolicy Bypass -File <copy> -SkipPrerequisites`, removes the copy, and starts `cader.exe` only on exit 0, else the script hint; `QuoteEveryPathInTheScriptUpdate` with a folder holding `'` and U+2019. Commit.
- [ ] 6.2 `StartUpdateHandlerShould`: a winget install as today; a script install opens the script tab (`FakeWindowsTerminal`); a script install with no `install.ps1` or no pwsh, and a hand install, answer `UpdateByHandOutcome` and open nothing. `OwnProcess` gains the kind, both scripts' paths, pwsh's location and the winget link's path. Commit.
- [ ] 6.3 Wording: `WordingOfOutcomesShould` for `UpdateByHandOutcome` (a failure tone); the two update hints; `WordingOfConfigShould` for `CheckForUpdates` and `LastUpdateCheck` by kind; `ToggleUpdateCheckOutcome` by kind. Commit.
- [ ] 6.4 Composition: the kind from `ProgramFolder.Of` with the real `LocalApplicationData` and `ProgramFiles` folders, the source from `UpdateSources`, the script path and pwsh into `OwnProcess` (untested wiring, `ConsoleComposition` and `SceneHost` together). Commit.

## 7. Moving to winget

- [ ] 7.1 `UpdateCheckShould`: a script install with winget found also lists the package from `FakePackageVersions` for winget and records whether it is listed (`UpdateCheckRecord.Checked` gains the property, `= null` in an older file, `StateFilesShould` covering both); a winget or hand install, or no winget, never asks; `MoveOffered` follows the kind, winget, the setting and the record; the first listing announces `StatusMessage.WingetPackageFound` once. Commit.
- [ ] 7.2 `TabScriptsShould.MoveToWinget`: waits for the process, runs `winget install --id Source191.Cader --exact --source winget` by full path, and only on exit 0 copies the installed `uninstall.ps1` to a temporary file, runs it with pwsh by full path, removes the copy and starts the winget link's `cader.exe` by full path; a failed uninstall still starts it with the left-copy hint; a failed winget install prints the unchanged-install hint and starts nothing; every path quoted. Commit.
- [ ] 7.3 `MoveToWingetHandlerShould` (`FakeWindowsTerminal`): opens the tab; no winget, no pwsh or no `uninstall.ps1` answers its outcome and opens nothing; the moved outcome makes the screen quit as an update does. Commit.
- [ ] 7.4 The dialogue (`DialogEffects`, `WhatsNewDialog`): with the move offered, `U` opens it even with no newer release, with Move to winget, Update now only when a newer release is known, and Later; Move to winget raises `MoveToWinget`. Wording for the button, lines, announcement, tab title and both hints, with `WordingShould` facts. Check whether start-up rewrites Windows Terminal's fragment with the new folder's `logo.ico`; if not, the tab's closing line says to run `cader setup-terminal`. Commit.

## 8. Documentation

- [ ] 8.1 README: remove the winget badge, the "Nearly here" banner and the winget install section; add Install (the one-liner; what the script checks for and offers to install, that git's and PowerShell 7's installers may ask for an administrator while Cader's own install never does, how to skip the check, and each prerequisite's own install page for doing it by hand) and Uninstall; reword the privacy line to "a daily, anonymous request to GitHub for Cader's newest release and that release's changelog". Check with `Select-String -Path README.md -Pattern winget` that nothing is left. Commit.
- [ ] 8.2 `docs\user-guide.md` Installing (the move to winget included), the Check for updates row and Privacy, `CONTRIBUTING.md` lines 74 and 80, and the `MAINTAINING.md` line that the release job attaches and attests both scripts, as the design's list says. Commit.
- [ ] 8.3 `.claude\rules\security.md` (the update and move tabs run the installed scripts by full path; Cader never downloads code; GitHub's `tag_name` reaches a version only through `ReleaseVersion.TryParse`), `windows.md` (the update facts for each kind and the move), `winget.md` (its paths and the update section), `src\Source191.Cader.Infrastructure\README.md`; `Assert-ClaudeContextBudget.ps1` passes. Commit.

## 9. Release

- [ ] 9.1 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` (a preview step above `main`; the owner wants a stable release soon after merging, since the one-liners answer 404 until one carries the scripts) and add a CHANGELOG `Unreleased` entry under Added (install, upgrade and uninstall with a one-line script from GitHub releases, offering the missing prerequisites; `U` updates a script install and moves it to winget once the package is approved). Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts` and `openspec validate install-from-github-releases --strict`. Commit.

## Owner checks

- On a machine missing git and PowerShell 7, run the one-liner as a standard user, answer yes, and see the UAC prompts and Cader installed whatever they answer.
- On a clean user account, run the one-liner in Windows PowerShell 5.1 and in PowerShell 7, open a new Windows Terminal window and run `cader --version`; run it again; run the uninstall one-liner.
- Once the winget package is approved, with a script install, press `U`, choose Move to winget, and see winget's Cader start, the script folder and PATH entry gone and the settings kept.
- Once a second stable release carries this change, with a script install of the first, press `U`, choose Update now, and see the tab install the new release and start it.

## Workflow follow-up

- Archive the change in the pull request that completes it.
