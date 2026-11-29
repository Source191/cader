# Tasks

**Implement with:** Opus 5.5 at high effort: two scripts that edit the user's PATH and replace a program folder, run through `irm | iex` on two PowerShell editions, plus a second update source, a second update tab and the wording for both install kinds, across the security rules for tab scripts.

Build on `main` once #395 has merged (or rebase onto it once). Each task is red, green, refactor, with a commit per step. Script tests dot-source the script and `Mock` its functions; none reaches the network, the real `%LOCALAPPDATA%` or the real PATH. C# tests use `C:\Users\me` fixtures, `FakePackageVersions` or a stub `HttpMessageHandler`, and never reach GitHub.

## 1. The install script

- [ ] 1.1 `Install.Tests.ps1`, `Install-Cader`: installs the x64 zip of a fake release (a `TestDrive` zip, `Get-CaderRelease` and `Save-CaderZip` mocked) into `<TestDrive>\Programs\Cader`, adds the folder to a mocked user PATH once, and says the version, architecture and folder. Commit.
- [ ] 1.2 `PicksArm64OnAnArmMachine`, `FallsBackToX64WhenTheReleaseHasNoArmBuild` (says it runs under emulation), `FailsWhenTheReleaseHasNoZipForTheMachine`. Commit.
- [ ] 1.3 `ReplacesAnOlderCopy` (no file of the old zip is left), `LeavesTheOldCopyWhenTheDownloadFails`, `RefusesWhenTheDigestDoesNotMatch`, `LeavesNoTemporaryFile`, `UnblocksTheZipBeforeExpanding`. Commit.
- [ ] 1.4 `RefusesWhileCaderRunsFromTheFolder` (`Get-CaderProcess` mocked; nothing downloaded), `AddsThePathEntryOnlyOnce` (an existing entry with a trailing backslash or other case counts), `KeepsUnexpandedEntries` (`%USERPROFILE%\bin` stays), `NeverCallsExit` (a failure is a terminating error). Commit.
- [ ] 1.5 `StopsInConstrainedLanguageMode` (the language mode behind a function) and `WarnsWhenAnotherCaderComesFirstOnThePath`. Commit.
- [ ] 1.6 `Get-UserPath`/`Set-UserPath` against Pester's `TestRegistry:` drive (raw read, `ExpandString` write), and the architecture read; run the 5.1 harness (`test\Scripts\fixtures\Install-Under51.ps1`, which dot-sources the script, replaces the network functions and installs a local zip) under `powershell.exe` as one fact, skipped where it is absent. Once, on the hosted `windows-11-arm` runner from an x64 pwsh, check the registry answers `ARM64`; record it with its date in `.claude\rules\windows.md` and the evidence in `docs\verified-facts\windows.md`. Commit.

- [ ] 1.7 Prerequisites, `Install.Tests.ps1` with every check, `Read-Host`, `winget` and Claude Code installer call mocked and none run: `ListsWhatIsMissingAndAsksOnce`, `InstallsEachWithWingetFromTheWingetSource` (the exact arguments for `Microsoft.WindowsTerminal`, `Microsoft.PowerShell`, `Git.Git`), `RunsClaudeCodesInstallerWhenAgreed` (or prints it, as the owner chose), `SaysWhichInstallersMayAskForAnAdministrator`, `CountsAnOldClaudeCodeAsMissing`, `GoesOnAfterAFailedPrerequisite`, `PrintsWhatIsMissingWithoutWinget`, `PrintsWhatIsMissingWhenDeclined`, `AsksNothingWhenNotInteractive`, `InstallsCaderWhateverTheAnswer`, `SkipsTheCheckWithSkipPrerequisites` and `WithTheEnvironmentVariable`. Before writing them, check the three ids and whether `Git.Git` offers a user-scope installer with `winget show --id <id> --exact --source winget` (and `--scope user`), and record the result with its date in `.claude\rules\winget.md`. Commit.

## 2. The uninstall script

- [ ] 2.1 `Uninstall.Tests.ps1`, `Uninstall-Cader`: removes the folder and every PATH entry naming it, keeps the others raw, keeps `<TestDrive>\Cader\config.json`, and says what it removed. Commit.
- [ ] 2.2 `SaysNothingIsInstalled` (succeeds, changes nothing), `RefusesWhileCaderRuns`, `LeavesAWingetInstall` (a `<TestDrive>\Microsoft\WinGet\Packages\Source191.Cader_winget` folder stays), and the closing lines the owner chose for settings and Terminal profiles. Commit.

## 3. The zip carries the script

- [ ] 3.1 `Compress-WingetBuild.Tests.ps1`: a publish folder without `install.ps1` fails; `Source191.Cader.csproj` copies the root `install.ps1` to the output beside `CHANGELOG.md`; `src\Source191.Cader\README.md` says why. Commit.

## 4. How Cader was installed

- [ ] 4.1 `InstallKindsShould`: `Script` for `C:\Users\me\AppData\Local\Programs\Cader` (any case, with or without a trailing separator), `Winget` inside `...\Microsoft\WinGet\Packages` or `C:\Program Files\WinGet\Packages`, `ByHand` for anything else, including `...\Programs\Cader-old` and `%LOCALAPPDATA%\Cader\local`. Commit.

## 5. The GitHub releases source

- [ ] 5.1 `GitHubReleaseVersionsShould` over a stub `HttpMessageHandler`: `releases/latest` with `tag_name` `v0.22.0` lists 0.22.0; a draft, a prerelease, an unreadable tag, a 404, a 403 rate limit, unreadable JSON and a timeout learn nothing; the request carries the `Cader/<version>` user agent. Commit.
- [ ] 5.2 Move `NotesAsync` into `ReleaseChangelog`, used by both adapters; `WingetPackageVersionsShould`'s notes facts pass unchanged and `GitHubReleaseVersionsShould` gains the same. Commit.
- [ ] 5.3 `UpdateSourcesShould`: `GitHubReleases` for `Script` and `ByHand`, `WingetCommunity` for `Winget` (or as the owner chose), a switch with no discard. Commit.

## 6. The update key by install kind

- [ ] 6.1 `TabScriptsShould.UpdateAScriptInstall`: the tab waits for the process, copies the installed `install.ps1` to a temporary file, runs it with the located pwsh by full path with `-NoProfile -ExecutionPolicy Bypass -File <copy> -SkipPrerequisites`, removes the copy, and starts `cader.exe` only on exit 0, else the script hint; `QuoteEveryPathInTheScriptUpdate` with a folder holding `'` and U+2019. Commit.
- [ ] 6.2 `StartUpdateHandlerShould`: a winget install as today; a script install opens the script tab (`FakeWindowsTerminal`); a script install with no `install.ps1` or no pwsh, and a hand install, answer `UpdateByHandOutcome` and open nothing. `OwnProcess` gains the kind, the script's path and pwsh's location. Commit.
- [ ] 6.3 Wording: `WordingOfOutcomesShould` for `UpdateByHandOutcome` (a failure tone); the two update hints; `WordingOfConfigShould` for `CheckForUpdates` and `LastUpdateCheck` by kind; `ToggleUpdateCheckOutcome` by kind. Commit.
- [ ] 6.4 Composition: the kind from `ProgramFolder.Of` with the real `LocalApplicationData` and `ProgramFiles` folders, the source from `UpdateSources`, the script path and pwsh into `OwnProcess` (untested wiring, `ConsoleComposition` and `SceneHost` together). Commit.

## 7. Documentation

- [ ] 7.1 README: remove the winget badge, the "Nearly here" banner and the winget install section; add Install (the one-liner; what the script checks for and offers to install, that git's and PowerShell 7's installers may ask for an administrator while Cader's own install never does, how to skip the check, and each prerequisite's own install page for doing it by hand) and Uninstall; reword the privacy line to "a daily, anonymous request to GitHub for Cader's newest release and that release's changelog". Check with `Select-String -Path README.md -Pattern winget` that nothing is left. Commit.
- [ ] 7.2 `docs\user-guide.md` Installing, the Check for updates row and Privacy, `CONTRIBUTING.md` lines 74 and 80, and the `MAINTAINING.md` line about `install.ps1` being live at merge, as the design's list says. Commit.
- [ ] 7.3 `.claude\rules\security.md` (the update tab runs the installed script by full path; Cader never downloads code; GitHub's `tag_name` reaches a version only through `ReleaseVersion.TryParse`), `windows.md` (the update facts for both kinds), `winget.md` (its paths and the update section), `src\Source191.Cader.Infrastructure\README.md`; `Assert-ClaudeContextBudget.ps1` passes. Commit.

## 8. Release

- [ ] 8.1 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` (a preview step above `main`, or the stable version the owner chose) and add a CHANGELOG `Unreleased` entry under Added (install, upgrade and uninstall with a one-line script from GitHub releases; `U` updates a script install). Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts` and `openspec validate install-from-github-releases --strict`. Commit.

## Owner checks

- On a machine missing git and PowerShell 7, run the one-liner as a standard user, answer yes, and see the UAC prompts and Cader installed whatever they answer.
- On a clean user account, run the one-liner in Windows PowerShell 5.1 and in PowerShell 7, open a new Windows Terminal window and run `cader --version`; run it again; run the uninstall one-liner.
- Once a second stable release carries this change, with a script install of the first, press `U`, choose Update now, and see the tab install the new release and start it.

## Workflow follow-up

- Archive the change in the pull request that completes it.
