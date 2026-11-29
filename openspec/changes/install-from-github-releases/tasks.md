# Tasks

**Implement with:** Opus 5.5 at high effort: two scripts that edit the user's PATH, replace a program folder, offer to install four prerequisites and remove settings on request, run through `irm | iex` on two PowerShell editions, plus a second update source, a preview channel, a script update tab and the wording for each install kind, across the security rules for tab scripts.

Step 9b of `openspec\implementation-plan.md`. Each task is red, green, refactor, with a commit per step. Script tests dot-source the script and `Mock` its functions; none reaches the network, the real `%LOCALAPPDATA%`, the real PATH, winget, the Claude Code installer or a real `cader`. C# tests use `C:\Users\me` fixtures, `FakePackageVersions` or a stub `HttpMessageHandler`, and never reach GitHub.

## 1. The install script

- [ ] 1.1 `Install.Tests.ps1`, `Install-Cader`: installs the x64 zip of a fake release (a `TestDrive` zip, the release lookup and the download mocked) into `<TestDrive>\Programs\Cader`, adds the folder to a mocked user PATH once, and says the version, architecture and folder. Commit.
- [ ] 1.2 Picks arm64 on an Arm machine, falls back to x64 when the release has no Arm build (saying it runs under emulation), fails when the release has no zip for the machine. Commit.
- [ ] 1.3 Replaces an older copy (no file of the old zip is left), leaves the old copy when the download fails, refuses when the digest does not match, leaves no temporary file, unblocks the zip before expanding. Commit.
- [ ] 1.4 Refuses while Cader runs from the folder (nothing downloaded), adds the PATH entry only once (an existing entry with a trailing backslash or other case counts), keeps unexpanded entries (`%USERPROFILE%\bin` stays), never calls `exit` (a failure is a terminating error). Commit.
- [ ] 1.5 Stops in Constrained Language Mode (the language mode behind a function) and warns when another Cader comes first on the PATH. Commit.
- [ ] 1.6 `Get-UserPath`/`Set-UserPath` against Pester's `TestRegistry:` drive (raw read, `ExpandString` write), and the architecture read; run the 5.1 harness (`test\Scripts\fixtures\Install-Under51.ps1`, which dot-sources the script, replaces the network and PATH functions and installs a local zip) under `powershell.exe` as one fact, skipped where it is absent. Once, on the hosted `windows-11-arm` runner from an x64 pwsh, check the registry answers `ARM64`; record it with its date in `.claude\rules\windows.md` and the evidence in `docs\verified-facts\windows.md`. Commit.
- [ ] 1.7 Prerequisites, with every check, `Read-Host`, `winget` and Claude Code installer call mocked and none run: lists what is missing and asks once; installs each with winget from the winget source (the exact arguments for `Microsoft.WindowsTerminal`, `Microsoft.PowerShell`, `Git.Git`); runs Claude Code's installer when agreed (in the same prompt); says which installers may ask for an administrator; counts an old Claude Code as missing; goes on after a failed prerequisite; prints what is missing without winget and when declined; asks nothing when not interactive; installs Cader whatever the answer; skips the check with `-SkipPrerequisites` (through `& ([scriptblock]::Create(...)) -SkipPrerequisites` over the script's text). Before writing them, check the three ids and the user-scope installers with `winget show --id <id> --exact --source winget` (and `--scope user`), and record the result with its date in `.claude\rules\winget.md`. Commit.
- [ ] 1.8 `-Prerelease`: installs the newest non-draft release from the release list and writes `preview` to `update-channel.txt`; without it `stable` is written, over a preview install too. Commit.

## 2. The uninstall script

- [ ] 2.1 `Uninstall.Tests.ps1`, `Uninstall-Cader`: runs the installed `cader setup-terminal --remove --yes` by its full path (mocked), removes the folder and every PATH entry naming it, keeps the others raw, keeps `<TestDrive>\Cader\config.json` when the answer is no or empty, and says what it removed. Commit.
- [ ] 2.2 Says nothing is installed (succeeds, changes nothing), refuses while Cader runs (asks nothing), leaves a winget install (a `<TestDrive>\Microsoft\WinGet\Packages\Source191.Cader_winget` folder stays), carries on when the installed `cader.exe` is missing or `setup-terminal --remove` fails (saying so and naming the command). Commit.
- [ ] 2.3 Settings: asks once with No as the default; a yes or `-RemoveSettings` deletes Cader's own files (config, accounts, update check, last run, tabs, recent, created, the earlier versions' files, the logs, the crash log and left-over `.tmp` files) and keeps the `local` folder and a file Cader did not write; a non-interactive session asks nothing and keeps them. Commit.

## 3. The scripts ship in every release

- [ ] 3.1 `Compress-WingetBuild.Tests.ps1`: a publish folder without `install.ps1` or `uninstall.ps1` fails; `Source191.Cader.csproj` copies both root scripts to the output beside `CHANGELOG.md`; `src\Source191.Cader\README.md` says why. Commit.
- [ ] 3.2 `pipeline.yml`: the win-x64 leg copies both scripts into its release artefact; the release job finds exactly one of each, attests them with the zips and attaches them to the GitHub Release. Check on the next release that both assets and their attestations are there, and that `gh attestation verify install.ps1 --repo Source191/cader` passes. Commit.

## 4. How Cader was installed

- [ ] 4.1 `InstallKindsShould`: `Script` for `C:\Users\me\AppData\Local\Programs\Cader` (any case, with or without a trailing separator), `Winget` inside `...\Microsoft\WinGet\Packages` or `C:\Program Files\WinGet\Packages`, `LocalBuild` for `...\AppData\Local\Cader\local` or a `-local.<timestamp>` version anywhere, `ByHand` for anything else, including `...\Programs\Cader-old`. Commit.
- [ ] 4.2 `UpdateChannelsShould`: `Preview` for a script install whose `update-channel.txt` reads `preview`; `Stable` for `stable`, a missing or unreadable marker, and any other kind with a marker; `Local` for a local build. Commit.

## 5. The GitHub releases source

- [ ] 5.1 `GitHubReleaseVersionsShould` over a stub `HttpMessageHandler`: on the stable channel `releases/latest` with `tag_name` `v0.22.0` lists 0.22.0; a draft, a prerelease, an unreadable tag, a 404, a 403 rate limit, unreadable JSON and a timeout learn nothing; on the preview channel the release list's non-draft tags are listed, prereleases included; the request carries the `Cader/<version>` user agent. Commit.
- [ ] 5.2 Move `NotesAsync` into `ReleaseChangelog`, used by both adapters; `WingetPackageVersionsShould`'s notes facts pass unchanged and `GitHubReleaseVersionsShould` gains the same. Commit.
- [ ] 5.3 `UpdateSourcesShould`: `GitHubReleases` for `Script`, `ByHand` and `LocalBuild`, `WingetCommunity` for `Winget`, a switch with no discard. Commit.
- [ ] 5.4 `UpdateCheckRuleShould` and `UpdateCheckShould` by channel: the preview channel checks a prerelease running version and offers a newer prerelease; the stable channel never offers a recorded prerelease; the local channel never checks and answers `UpdateStatus.LocalBuild`. Commit.

## 6. The update key by install kind

- [ ] 6.1 `TabScriptsShould.UpdateAScriptInstall`: the tab waits for the process, copies the installed `install.ps1` to a temporary file, runs it with the located pwsh by full path with `-NoProfile -ExecutionPolicy Bypass -File <copy> -SkipPrerequisites` (and `-Prerelease` on the preview channel), removes the copy, and starts `cader.exe` only on exit 0, else the script hint; every path quoted, with a folder holding `'` and U+2019. Commit.
- [ ] 6.2 `StartUpdateHandlerShould`: a winget install as today; a script install opens the script tab (`FakeWindowsTerminal`); a script install with no `install.ps1` or no pwsh, a hand install and a local build answer `UpdateByHandOutcome` and open nothing. `OwnProcess` gains the kind, the channel, the program folder and pwsh's location. `SelfUpdateShould`: a local build's status refuses with `StatusMessage.LocalBuild`. Commit.
- [ ] 6.3 Wording: `UpdateByHandOutcome` (a failure tone), `StatusMessage.LocalBuild` (a warning tone), the two update hints, and `CheckForUpdates`, `LastUpdateCheck` and `ToggleUpdateCheckOutcome` naming GitHub. Commit.
- [ ] 6.4 Composition: the kind from `ProgramFolder.Of` and the version with the real `LocalApplicationData` and `ProgramFiles` folders, the channel, the source from `UpdateSources`, the program folder and pwsh into `OwnProcess` (untested wiring, `ConsoleComposition` and `SceneHost` together). Commit.

## 7. Documentation

- [ ] 7.1 README: remove the winget badge, the "Nearly here" banner and the winget install section; add Install (the one-liner; what the script checks for and offers to install, that git's and PowerShell 7's installers may ask for an administrator while Cader's own install never does, how to skip the check, and each prerequisite's own install page for doing it by hand) and Uninstall (the one-liner, the settings question and `-RemoveSettings`); reword the privacy line to "a daily, anonymous request to GitHub for Cader's newest release and that release's changelog". Check with `Select-String -Path README.md -Pattern winget` that nothing is left. Commit.
- [ ] 7.2 `docs\user-guide.md` Installing, the Check for updates row and Privacy; `CONTRIBUTING.md`'s two install-local lines; `MAINTAINING.md`: the release job attaches and attests both scripts, and `-Prerelease` for trying previews and returning to stable, as the design's list says. Commit.
- [ ] 7.3 `.claude\rules\security.md` (the update tab runs the installed script by full path; Cader never downloads code; GitHub's `tag_name` reaches a version only through `ReleaseVersion.TryParse`), `windows.md` (the update facts for each kind), `winget.md` (the prerequisite ids and scopes), `src\Source191.Cader.Infrastructure\README.md`; `Assert-ClaudeContextBudget.ps1` passes. Commit.

## 8. Release

- [ ] 8.1 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` and add a CHANGELOG `Unreleased` entry under Added (install, upgrade and uninstall with a one-line script from GitHub releases, offering the missing prerequisites; `U` updates a script install). Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts` and `openspec validate install-from-github-releases --strict`. Commit.

## Owner checks

- On a machine missing git and PowerShell 7, run the one-liner as a standard user, answer yes, and see any UAC prompts and Cader installed whatever they answer.
- On a clean user account, run the one-liner in Windows PowerShell 5.1 and in PowerShell 7, open a new Windows Terminal window and run `cader --version`; run it again; run the uninstall one-liner, once answering no and once with `-RemoveSettings`.
- Once a second stable release carries this change, with a script install of the first, press `U`, choose Update now, and see the tab install the new release and start it.
- With `-Prerelease`, install a preview, see the next preview offered and `U` install it; run the one-liner without it and see the stable channel recorded.

## Workflow follow-up

- Archive the change in the pull request that completes it.
