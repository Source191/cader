## Context

Every stable GitHub Release carries `cader_<version>_win-x64.zip` and, from 0.22.0, `cader_<version>_win-arm64.zip`; `releases/latest` is the newest stable one (0.21.1 on 29 November 2026, x64 only), and each asset's `digest` is its `sha256:`. The zip is flat: `cader.exe`, `libonigwrap.dll`, `CHANGELOG.md`, `logo.ico`, `THIRD-PARTY-NOTICES.txt` (`Compress-WingetBuild.ps1`).

The update path today: `UpdateCheck` asks `IPackageVersions.ListAsync` (`WingetPackageVersions`, winget-pkgs' version folders) at most once a day and `NotesAsync` (the changelog at `v<version>`) for a newer one; `U` raises `StartUpdate`, whose handler opens `TabScripts.Update` (wait for this Cader, `winget upgrade --id Source191.Cader --exact --source winget`, start Cader only on exit 0) or answers `WingetMissingOutcome`. `SharedParts` resolves the program's real folder with `ProgramFolder.Of`, following winget's link. `tools\install-local.ps1` publishes `<Version>-local.<timestamp>` into `%LOCALAPPDATA%\Cader\local`.

## Goals / Non-Goals

**Goals:** a one-line install, upgrade and uninstall with no administrator rights for Cader itself, offering the prerequisites that are missing; a script install told of releases and updated by `U`; previews through the script for the owner; no winget in the README.

**Non-Goals:** recommending previews to users, signing, any move between install kinds, changing winget packaging.

## Decisions

### 1. The scripts are functions with a guarded entry point

Each script opens with its parameters (`install.ps1`: `[switch] $SkipPrerequisites`, `[switch] $Prerelease`; `uninstall.ps1`: `[switch] $RemoveSettings`), defines its work as functions (`Install-Cader` and `Uninstall-Cader`, with the release lookup, the download, `Get-CaderUserPath`, `Set-CaderUserPath`, `Get-CaderProcess` and the prerequisite checks beneath, every name carrying `Cader` because `iex` defines them in the user's session) and ends with `if ($MyInvocation.InvocationName -ne '.') { Install-Cader ... }`. Run through `irm | iex`, through a scriptblock or with `-File`, it installs; dot-sourced by a test, it only defines the functions, which Pester's `Mock` then replaces. `Install-Cader` and `Uninstall-Cader` take `-LocalAppData` (default `[Environment]::GetFolderPath('LocalApplicationData')`), and `Install-Cader` `-Architecture`, so a test points both at `TestDrive` and a fixed value.

- **Never `exit`:** under `iex` it would close the user's window. A failure is a terminating error with a plain sentence, so `iex` shows it and the window stays, and `pwsh -File` exits 1, which the update tab reads.
- **Nothing leaks into the session:** `$ErrorActionPreference` and `$ProgressPreference` are set inside the entry functions, so `iex` leaves the user's own preferences as they were.
- **Both editions:** cmdlets and syntax that Windows PowerShell 5.1 has: `Invoke-RestMethod` and `Invoke-WebRequest -UseBasicParsing`, `Expand-Archive`, `Get-FileHash`, `Unblock-File`; TLS 1.2 added to `[Net.ServicePointManager]::SecurityProtocol`; `$ProgressPreference = 'SilentlyContinue'` while downloading (5.1's progress bar slows a 40 MB download many times over).
- **Constrained Language Mode:** when `$ExecutionContext.SessionState.LanguageMode` is not `FullLanguage`, nothing is changed and the error names the release page and the three manual steps (download, extract, add to PATH).

### 2. What `install.ps1` does, in order

1. **Prerequisites:** checked and offered first (decision 12), unless `-SkipPrerequisites`.
2. **Running Cader:** any `cader` process whose `Path` is inside the install folder stops the install with its ids and "quit Cader and run this again" (files in use), before anything is downloaded. It never ends one, unlike `tools\install-local.ps1`: a user's console is theirs, and the update tab has already waited for its own.
3. **Release:** `GET https://api.github.com/repos/Source191/cader/releases/latest` with a `User-Agent`, or with `-Prerelease` `releases?per_page=30` and the first release that is not a draft (GitHub lists the newest first); a 404 (no stable release), a rate limit or no matching asset stops with a sentence naming the release page.
4. **Architecture:** the native one, read from `HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment` `PROCESSOR_ARCHITECTURE` (`ARM64` or `AMD64`), because an x64 PowerShell under emulation on Arm answers x64 for its own process. On Arm it takes `cader_<version>_win-arm64.zip`, or `win-x64` with a line saying it runs under emulation when the release has none.
5. **Download:** to a new file in the temporary folder; when the asset has a `digest`, the file's SHA-256 must match it, else it stops. `Unblock-File` before expanding, so no extracted file carries the mark of the web.
6. **Replace:** expand into `Programs\Cader.new` beside the install folder, check it holds `cader.exe`, write `update-channel.txt` (`stable`, or `preview` with `-Prerelease`) there, then rename the old folder to `Cader.old` (which fails cleanly while one of its files is in use), rename the new one into place (putting the old one back if that fails) and remove `Cader.old`, so a failed download, expansion or swap leaves the old copy working. The temporary zip and a left-over `Cader.new` are removed.
7. **PATH:** the user PATH is read raw (`(Get-Item HKCU:\Environment).GetValue('Path', '', 'DoNotExpandEnvironmentNames')`) and written back as `ExpandString`, so its `%USERPROFILE%`-style entries survive (`[Environment]::SetEnvironmentVariable` would expand them); the folder is added only when no entry, expanded and without a trailing backslash, equals it (`OrdinalIgnoreCase`). Then `WM_SETTINGCHANGE` is broadcast and the folder is added to this session's `$env:Path`, so `cader` works in the same window. Never the machine PATH.
8. **Says what it did:** "Installed Cader 0.22.0 (win-arm64) in C:\Users\me\AppData\Local\Programs\Cader", "replacing 0.21.1" when there was one (read from the old `cader.exe`'s product version), the PATH line when it added one, and a warning when `Get-Command cader` still resolves elsewhere (a winget link or an old dotnet tool shim first on the PATH).

**Scripts blocked:** `irm | iex` is not subject to the execution policy (it runs no script file), so the policy cannot block the one-liner; Constrained Language Mode is handled above. The update tab passes `-ExecutionPolicy Bypass`, which only a Group Policy setting overrides; the tab then shows PowerShell's refusal and the hint.

### 3. `uninstall.ps1`

1. **Nothing installed:** when `%LOCALAPPDATA%\Programs\Cader` does not exist it says "Cader is not installed in <folder>; nothing to remove", changes nothing and succeeds.
2. **Running Cader:** refuses while a Cader runs from the folder, as the install does, before asking or changing anything.
3. **Settings:** asks once "Also remove your settings and history? [y/N]", where anything but yes keeps them; in a non-interactive session (`[Environment]::UserInteractive` false or input redirected) it asks nothing and keeps them; `-RemoveSettings` says yes without asking.
4. **Terminal profiles:** runs that copy's `cader setup-terminal --remove --yes` by the full path of its `cader.exe`, so the fragment and the entries setup added to Windows Terminal's settings go with it (the user asked to uninstall, so it does not ask again). When that `cader.exe` is missing or exits non-zero it says so and how to remove them by hand (the profiles in Windows Terminal's settings, the `Fragments\Cader` folder), and carries on.
5. **Program and PATH:** removes the folder and every user PATH entry equal to it (the install's comparison), keeping the others raw.
6. **Settings, when chosen:** deletes only the files Cader writes in `%LOCALAPPDATA%\Cader`, named from the code: `config.json`, `accounts.json`, `update-check.json`, `last-run.json` and the `tabs`, `recent` and `created` folders (`JsonFileStore`), the `recent.json`, `created.json` and `sessions.json` files and the `descriptions` folder of earlier versions, `cader.log` and `cader.log.1` (`SharedParts`, `DiagnosticFile`), `last-crash.log` (`CrashFile`), and a write's left-over `<file>.<guid>.tmp`; then the folder itself only if nothing else is left. It never touches the `local` folder of local builds, Claude Code's own folder, a winget package folder or link.
7. **Says what it did:** what it removed, and where it kept the settings when they stay.

### 4. The scripts ship in every release, twice

- **As release assets:** the check job's win-x64 leg copies `install.ps1` and `uninstall.ps1` beside its zip and release notes in its release artefact (the release job checks nothing out); the release job finds exactly one of each, attests them with the zips and attaches them to every GitHub Release, so the one-liners are `irm https://github.com/Source191/cader/releases/latest/download/install.ps1 | iex` and the same for `uninstall.ps1`: a new install only ever runs a released script, never `main`. `releases/latest/download/<asset>` redirects to the latest stable release's asset, which both editions' `irm` follow.
- **Inside the zip:** `Source191.Cader.csproj` copies both scripts to the output beside `CHANGELOG.md`, and `Compress-WingetBuild.ps1` expects them, so every installed copy holds the scripts that came with it. `U` runs that copy: Cader never downloads code to run. The trade-off: a fix to the script reaches an update one release late, since the update runs the previous release's copy.

### 5. Install kind from the program folder and the version

`Domain\InstallKind` is `Winget`, `Script`, `LocalBuild` or `ByHand`; `Application\InstallKinds.Of(FolderPath program, ToolVersion running, FolderPath localAppData, FolderPath programFiles)` answers:

- **`LocalBuild`** when the program folder (from `ProgramFolder.Of`) is `<localAppData>\Cader\local`, where `tools\install-local.ps1` puts every build, or the version's prerelease label starts `local.` (`<Version>-local.<timestamp>`, a build published from a working copy and run from anywhere). Either is enough: `install-local.ps1 -FromArtifact` puts a CI or prerelease zip, whose version has no `local.`, in that folder.
- **`Script`** when the program folder is `<localAppData>\Programs\Cader`.
- **`Winget`** when it is inside `<localAppData>\Microsoft\WinGet\Packages` or `<programFiles>\WinGet\Packages`.
- **`ByHand`** otherwise (a zip extracted anywhere else).

Comparisons are `FolderPath`'s (`OrdinalIgnoreCase` on full paths). The composition passes the real folders; tests pass `C:\Users\me` fixtures.

### 6. The update source and channel by install kind

- **The source:** `Application\UpdateSources.For(InstallKind)` answers which `IPackageVersions` the composition hands the check: `GitHubReleases` for `Script`, `ByHand` and `LocalBuild` (which never asks), `WingetCommunity` for `Winget`, so nothing changes for winget installs when the package is approved.
- **The channel:** `Domain\UpdateChannel` is `Stable`, `Preview` or `Local`. `Application\UpdateChannels.Of(InstallKind, FolderPath program, IFolders)` answers `Local` for a local build, `Preview` for a script install whose `update-channel.txt` first line reads `preview` (trimmed, any case), and `Stable` for everything else, a missing or unreadable marker included.
- **The rule:** `UpdateCheckRule` takes the channel. `Stable` is today's rule (only a stable running version checks, prereleases are skipped, a recorded prerelease is never offered); `Preview` lets a prerelease running version check and counts prereleases as releases; `Local` never checks and its status is `UpdateStatus.LocalBuild`, whatever the setting.
- **GitHub's releases:** `Adapters\Packages\GitHubReleaseVersions` (one anonymous request, 3 seconds, the `Cader/<version>` user agent) asks `releases/latest` on the stable channel and lists its `tag_name` without the leading `v` when it parses as a stable `ReleaseVersion` and the release is not a draft or prerelease; on the preview channel it asks `releases?per_page=30` and lists every non-draft release's tag that parses as a version. Anything else is `NothingLearned`.
- **The notes:** `NotesAsync` moves from `WingetPackageVersions` into a `ReleaseChangelog` both adapters use, unchanged. The update-check record does not say which source or channel wrote it; a machine that changes install kind follows the old answer for at most a day.

### 7. `U` by install kind

`OwnProcess` gains the `InstallKind`, the `UpdateChannel`, the program folder and PowerShell's `ProgramLocation` (the one `WindowsTerminal` already uses). `StartUpdateHandler` switches over the kind with no discard:

- **Winget:** as today, `TabScripts.Update` or `WingetMissingOutcome`.
- **Script:** `TabScripts.ScriptUpdate`, or `UpdateByHandOutcome` when `install.ps1` is missing from the folder as the key is pressed (`IFolders.FileExists`) or PowerShell is not found. The tab: `Wait-Process` on this Cader's id; copy the installed `install.ps1` to a new temporary file (the install replaces the folder it sits in); `& <pwsh> -NoProfile -ExecutionPolicy Bypass -File <copy> -SkipPrerequisites`, with `-Prerelease` on the preview channel; remove the copy; start `cader.exe` by its full path only when the script's exit code is 0, else the script-install hint. Every path goes through `PowerShellScript.Quote`; the script's text is never read or interpolated; the tab reaches `wt.exe` Base64-encoded as every tab does (`security.md`).
- **ByHand and LocalBuild:** `UpdateByHandOutcome`: no tab, the console stays, the status line says to press `U` and choose Release page. A local build never gets this far: its status is `UpdateStatus.LocalBuild`, so `SelfUpdate.Decide` refuses with `StatusMessage.LocalBuild` ("This is a local build: rerun tools\install-local.ps1 to update it.") and no dialogue opens.

### 8. The preview channel

`install.ps1 -Prerelease` is for the owner to try previews. It installs the newest release including previews (decision 2), records `preview` in `update-channel.txt`, and from then on the check offers the newest release including previews and `U` passes `-Prerelease` again, so the install stays on the channel. Running the one-liner without `-Prerelease` writes `stable` and returns it to stable releases (from the next newer stable one, since the script installs the latest stable release, which may be older than the preview installed). It is documented in `MAINTAINING.md` only.

### 9. Wording

- **`UpdateFailedHint`** splits: winget's stays as `WingetUpdateFailedHint`; `ScriptUpdateFailedHint` says "Cader: the update failed. If it says Cader is running, quit every Cader that is still open, then press U in Cader again, or run the install command from the README."
- **`UpdateByHandOutcome`:** "This copy of Cader cannot update itself: press U and choose Release page to download <version>." One sentence for a hand install and for a script install missing its script or PowerShell.
- **`StatusMessage.LocalBuild`:** the local build's line above, with the notice tone `UpdateCheckOff` has.
- **Config and outcomes:** `CheckForUpdates`, `LastUpdateCheck` and `ToggleUpdateCheckOutcome` name GitHub, which both sources are read through (winget-pkgs through GitHub's contents API), so `Wording` needs no install kind: "Whether to ask GitHub once a day for a newer release, which U then installs."

### 10. Documentation: which winget mentions change

- **README, all removed:** the "winget: awaiting approval" badge, the "Nearly here" banner, the `winget install` section and its text ("That brings Windows Terminal...", "winget picks the build...", "The one thing it cannot bring..."), "The user guide covers installing without winget", and the privacy line, which becomes "a daily, anonymous request to GitHub for Cader's newest release and that release's changelog". The install section says what the script checks and offers (decision 12), and links each one's own installer as the fallback.
- **`docs\user-guide.md`, changed:** Installing (the script first; "What winget brings", "Upgrading", "Uninstalling", "Without winget" and "Previews" reworded for the script, with no winget line; previews named as GitHub prereleases to extract by hand, never `-Prerelease`); the Check for updates row and Privacy name GitHub.
- **`CONTRIBUTING.md`, changed:** "as winget would install it" and "so `cader` still runs your winget install" say "an installed release". **Stay:** the `winget install` lines for a contributor's own tools and the CI and `publish.yml` lines.
- **`MAINTAINING.md`:** the winget section and table row stay (publishing). **Added:** the release job attaches and attests both scripts, so a script change reaches users with the next stable release; trying previews with `-Prerelease` and returning to stable.
- **`Wording.GitNotFound`** keeps its `winget install --id Git.Git` hint: it is about installing git, not Cader.
- **Follow-up, not this change:** once the winget package is approved, the README offers winget as the second way to install, says it may lag behind GitHub releases and that the install script gets new releases soonest, and describes the switch by hand: `uninstall.ps1`, then `winget install`.

### 11. Built on the stack

Step 9b of `openspec\implementation-plan.md`, on step 9a. It edits the update wording, the install sections, `OwnProcess` and the package versions' construction, beside the stack's other changes to the same files.

### 12. Prerequisites, checked and offered before Cader

`Install-Cader` first runs the prerequisite check, which answers each missing one; Cader's own install follows whatever happens.

- **The checks:** Windows Terminal by `wt.exe` on the PATH or `Get-AppxPackage Microsoft.WindowsTerminal` (Windows 11 22H2 and later ship it); PowerShell 7 by `pwsh.exe` on the PATH or under `$env:ProgramFiles\PowerShell\7`; git by `git.exe` on the PATH; Claude Code by `claude.exe` on the PATH or in `~\.local\bin`, and `claude --version` reading 2.1.309 or later (older counts as missing, with the version found). Each check is a function the tests mock.
- **The offer:** one list of what is missing and how each will be installed, Claude Code included, then one `Read-Host` question, `Install them now? [Y/n]`. Yes installs each in turn; a failure is reported and the next goes on. Afterwards the session's `$env:Path` is read again from the user and machine PATH, so Cader's install sees what was added.
- **How each is installed:** `winget install --id <id> --exact --source winget --accept-package-agreements --accept-source-agreements` by winget's full path, with ids `Microsoft.WindowsTerminal`, `Microsoft.PowerShell` and `Git.Git`, and `--scope user` for the last two. Only Cader's own package awaits approval. Claude Code: its official installer, `irm https://claude.ai/install.ps1 | iex`, run in a child `powershell.exe -NoProfile -Command` by its full path so its own errors cannot stop this script, followed by adding `~\.local\bin` to the user PATH as the README does today.
- **What winget offers (29 November 2026, winget 1.29.380, x64):** `Microsoft.WindowsTerminal` 1.25.3131.0 is an MSIX bundle; `Microsoft.PowerShell` 7.7.0.0 answers its MSIX bundle for every scope; `Git.Git` 2.56.1 answers its Inno Setup installer for `--scope user` as for machine (`winget.md`).
- **Administrator rights:** Cader's own install never needs them. git's installer can still raise a UAC prompt and PowerShell 7's has been an MSI before, so the offer says those two may ask for an administrator. Windows Terminal (an MSIX package) and Claude Code install for the user alone.
- **When it cannot offer:** with no `winget.exe` on the PATH, when the user answers no, or when the session is not interactive, it prints each missing prerequisite and its install command or page, then installs Cader. Nothing it prints names a winget command when winget is missing.
- **Skipping the check:** `-SkipPrerequisites`, given as `& ([scriptblock]::Create((irm https://github.com/Source191/cader/releases/latest/download/install.ps1))) -SkipPrerequisites`, the simplest form that passes a parameter through the release link; no environment variable. The update tab always passes it: a running Cader already had them, and the tab must not stop on a question.

## Risks / Trade-offs

- [A prerequisite install raises UAC or fails mid-way] → each is reported and Cader's install goes on.
- [Claude Code's installer comes from the network inside this script] → the same command the README gives today, run in a child process, only after the user agrees.
- [The one-liners answer 404 until a stable release carries the scripts] → the change ships in a stable release soon after merging.
- [The update runs the previous release's script] → accepted for never downloading code; a broken script is fixed by rerunning the README's one-liner.
- [Two installs, script and winget, both on the PATH] → the install warns when another `cader` comes first; the uninstall leaves the winget one.
- [The uninstall removes settings another Cader still uses] → it asks first with No as the default, refuses while a Cader runs from its folder, deletes only Cader's own named files and never the local builds' folder.
- [Arm detection under emulation] → read from the registry, to be verified once on the `windows-11-arm` runner (task 1.6) and recorded in `windows.md`.
- [GitHub's anonymous rate limit, 60 requests an hour per address] → at most two requests a day per Cader and one per install.

## Owner's decisions (29 November 2026)

- **No move to winget:** Cader never suggests switching install method on an upgrade; winget stays a second install option for when it is approved, a README follow-up (decision 10).
- **README:** no winget mention now.
- **One-liner address:** both scripts are attached to each release and the one-liners use `releases/latest/download/`; the copies inside the zip stay for `U` (decision 4).
- **Four kinds:** winget, script, local build and hand; a local build is offered no upgrade and `U` says to rerun `tools\install-local.ps1` (decisions 5 and 7).
- **Previews:** `-Prerelease` for the owner, documented in `MAINTAINING.md` only; the install records its channel and a preview-channel script install follows previews (decision 8).
- **Uninstall:** asks once whether to remove settings and history, default No, `-RemoveSettings` to say yes; deletes only Cader's own files, never `local`; runs the installed `cader setup-terminal --remove` first, carrying on when it cannot (decision 3).
- **Unchanged:** prerequisites offered once (`-SkipPrerequisites`), the SHA-256 check, the staging folder, the PATH kept raw, never `exit`, refusing while that copy runs, only script and hand installs reading GitHub releases, and `U` on a script install running the zip's `install.ps1` by pwsh's full path.
- **Release timing:** ship in a stable release soon after merging.
