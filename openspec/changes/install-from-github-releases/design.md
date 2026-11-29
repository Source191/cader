## Context

Every stable GitHub Release carries `cader_<version>_win-x64.zip` and, from 0.22.0, `cader_<version>_win-arm64.zip`; `releases/latest` is the newest stable one (0.21.1 on 29 November 2026, x64 only), and each asset's `digest` is its `sha256:`. The zip is flat: `cader.exe`, `libonigwrap.dll`, `CHANGELOG.md`, `logo.ico`, `THIRD-PARTY-NOTICES.txt` (`Compress-WingetBuild.ps1`).

The update path today: `UpdateCheck` asks `IPackageVersions.ListAsync` (`WingetPackageVersions`, winget-pkgs' version folders) at most once a day and `NotesAsync` (the changelog at `v<version>`) for a newer one; `U` raises `StartUpdate`, whose handler opens `TabScripts.Update` (wait for this Cader, `winget upgrade --id Source191.Cader --exact --source winget`, start Cader only on exit 0) or answers `WingetMissingOutcome`. `SharedParts` resolves the program's real folder with `ProgramFolder.Of`, following winget's link.

## Goals / Non-Goals

**Goals:** a one-line install, upgrade and uninstall with no administrator rights for Cader itself, offering the prerequisites that are missing; a script install told of releases and updated by `U`; a script install moved to winget once the package is approved; no winget in the README until then.

**Non-Goals:** previews through the script, signing, any other move between install kinds, changing winget packaging.

## Decisions

### 1. The scripts are functions with a guarded entry point

Each script opens with `param([switch] $SkipPrerequisites)` (the uninstall has no parameters), defines its work as functions (`Install-Cader` and `Uninstall-Cader`, with `Get-CaderRelease`, `Save-CaderZip`, `Get-UserPath`, `Set-UserPath`, `Get-CaderProcess` and the prerequisite checks beneath) and ends with `if ($MyInvocation.InvocationName -ne '.') { Install-Cader -SkipPrerequisites:$SkipPrerequisites }`. Run through `irm | iex`, through a scriptblock or with `-File`, it installs; dot-sourced by a test, it only defines the functions, which Pester's `Mock` then replaces. `Install-Cader` takes `-LocalAppData` (default `[Environment]::GetFolderPath('LocalApplicationData')`) and `-Architecture`, so a test points both at `TestDrive` and a fixed value.

- **Never `exit`:** under `iex` it would close the user's window. A failure is a terminating error with a plain sentence, so `iex` shows it and the window stays, and `pwsh -File` exits 1, which the update tabs read.
- **Both editions:** cmdlets and syntax that Windows PowerShell 5.1 has: `Invoke-RestMethod` and `Invoke-WebRequest -UseBasicParsing`, `Expand-Archive`, `Get-FileHash`, `Unblock-File`; TLS 1.2 added to `[Net.ServicePointManager]::SecurityProtocol`; `$ProgressPreference = 'SilentlyContinue'` while downloading (5.1's progress bar slows a 40 MB download many times over), restored after.
- **Constrained Language Mode:** when `$ExecutionContext.SessionState.LanguageMode` is not `FullLanguage`, nothing is changed and the error names the release page and the three manual steps (download, extract, add to PATH).

### 2. What `install.ps1` does, in order

1. **Prerequisites:** checked and offered first (decision 12), unless `-SkipPrerequisites`.
2. **Release:** `GET https://api.github.com/repos/Source191/cader/releases/latest` with a `User-Agent`; a 404 (no stable release), a rate limit or no matching asset stops with a sentence naming the release page.
3. **Architecture:** the native one, read from `HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment` `PROCESSOR_ARCHITECTURE` (`ARM64` or `AMD64`), because an x64 PowerShell under emulation on Arm answers x64 for its own process. On Arm it takes `cader_<version>_win-arm64.zip`, or `win-x64` with a line saying it runs under emulation when the release has none.
4. **Running Cader:** any `cader` process whose `Path` is inside the install folder stops the install with its ids and "quit Cader and run this again" (files in use). It never ends one, unlike `tools\install-local.ps1`: a user's console is theirs, and the update tab has already waited for its own.
5. **Download:** to a new file under `[IO.Path]::GetTempPath()`; when the asset has a `digest`, the file's SHA-256 must match it, else it stops. `Unblock-File` before expanding, so no extracted file carries the mark of the web.
6. **Replace:** expand into `Programs\Cader.new` beside the install folder, check it holds `cader.exe`, then remove the old folder and rename the new one into place, so a failed download or expansion leaves the old copy working. The temporary zip and a left-over `Cader.new` are removed.
7. **PATH:** the user PATH is read raw (`(Get-Item HKCU:\Environment).GetValue('Path', '', 'DoNotExpandEnvironmentNames')`) and written back as `ExpandString`, so its `%USERPROFILE%`-style entries survive (`[Environment]::SetEnvironmentVariable` would expand them); the folder is added only when no entry, expanded and without a trailing backslash, equals it (`OrdinalIgnoreCase`). Then `WM_SETTINGCHANGE` is broadcast and the folder is added to this session's `$env:Path`, so `cader` works in the same window. Never the machine PATH.
8. **Says what it did:** "Installed Cader 0.22.0 (win-arm64) in C:\Users\me\AppData\Local\Programs\Cader", "replacing 0.21.1" when there was one (read from the old `cader.exe`'s product version), the PATH line when it added one, and a warning when `Get-Command cader` still resolves elsewhere (a winget link or an old dotnet tool shim first on the PATH).

**Scripts blocked:** `irm | iex` is not subject to the execution policy (it runs no script file), so the policy cannot block the one-liner; Constrained Language Mode is handled above. The update tabs pass `-ExecutionPolicy Bypass`, which only a Group Policy setting overrides; the tab then shows PowerShell's refusal and the hint.

### 3. `uninstall.ps1`

Refuses while a Cader runs from the folder, as the install does; removes `%LOCALAPPDATA%\Programs\Cader` and every user PATH entry equal to it (the same comparison), keeping the others raw; says what it removed, or "Cader is not installed in <folder>; nothing to remove" and succeeds. It never touches `%LOCALAPPDATA%\Cader` (settings, state, the log), a winget package folder or link, or Windows Terminal. Before removing anything it says that Windows Terminal's Cader profiles are removed with `cader setup-terminal --remove`, to run first if they were set up; it never runs it. It ends by naming `%LOCALAPPDATA%\Cader` as kept and printing the one `Remove-Item -LiteralPath '<folder>' -Recurse` line that would delete it.

### 4. The scripts ship in every release, twice

- **As release assets:** `pipeline.yml`'s release job attaches `install.ps1` and `uninstall.ps1` to every GitHub Release beside the zips and attests them like the zips, so the one-liners are `irm https://github.com/Source191/cader/releases/latest/download/install.ps1 | iex` and the same for `uninstall.ps1`: a new install only ever runs a released script, never `main`. `releases/latest/download/<asset>` redirects to the latest stable release's asset, which both editions' `irm` follow.
- **Inside the zip:** `Source191.Cader.csproj` copies both scripts to the output beside `CHANGELOG.md`, and `Compress-WingetBuild.ps1` expects them, so every installed copy holds the scripts that came with it. `U` runs those copies: Cader never downloads code to run. The trade-off: a fix to the script reaches an update one release late, since the update runs the previous release's copy.

### 5. Install kind from the program folder

`Domain\InstallKind` is `Script`, `Winget` or `ByHand`; `Application\InstallKinds.Of(FolderPath program, FolderPath localAppData, FolderPath programFiles)` answers `Script` when the program folder (from `ProgramFolder.Of`) is `<localAppData>\Programs\Cader`, `Winget` when it is inside `<localAppData>\Microsoft\WinGet\Packages` or `<programFiles>\WinGet\Packages`, and `ByHand` otherwise (a zip extracted anywhere else, a local build). Comparisons are `OrdinalIgnoreCase` on full paths. The composition passes the real folders; tests pass `C:\Users\me` fixtures.

### 6. The update source by install kind

`Application\UpdateSources.For(InstallKind)` answers which `IPackageVersions` the composition builds: `GitHubReleases` for `Script` and `ByHand`, `WingetCommunity` for `Winget`, so nothing changes for winget installs when the package is approved. `Adapters\Packages\GitHubReleaseVersions` asks `releases/latest` (one anonymous request, 3 seconds, the `Cader/<version>` user agent) and lists its `tag_name` without the leading `v` when it parses as a stable `ReleaseVersion` and the release is not a draft or prerelease; anything else is `NothingLearned`. `NotesAsync` moves from `WingetPackageVersions` into a `ReleaseChangelog` both adapters use, unchanged. The update-check record does not say which source wrote it; a machine that changes install kind follows the old answer for at most a day.

### 7. `U` by install kind

`OwnProcess` gains the `InstallKind`, the program folder's `install.ps1` and `uninstall.ps1` paths, PowerShell's `ProgramLocation` (the one `WindowsTerminal` already uses) and the winget link's path (`%LOCALAPPDATA%\Microsoft\WinGet\Links\cader.exe`). `StartUpdateHandler` switches over the kind with no discard:

- **Winget:** as today, `TabScripts.Update` or `WingetMissingOutcome`.
- **Script:** `TabScripts.ScriptUpdate`, or `UpdateByHandOutcome` when the script is missing from the folder or PowerShell is not found. The tab: `Wait-Process` on this Cader's id; copy the installed `install.ps1` to a new temporary file (the install replaces the folder it sits in); `& <pwsh> -NoProfile -ExecutionPolicy Bypass -File <copy> -SkipPrerequisites`; remove the copy; start `cader.exe` by its full path only when `$LASTEXITCODE` is 0, else the script-install hint. Every path goes through `PowerShellScript.Quote`; the script's text is never read or interpolated; the tab reaches `wt.exe` Base64-encoded as every tab does (`security.md`).
- **ByHand:** `UpdateByHandOutcome`: no tab, the console stays, the status line says to press `U` and choose Release page.

### 8. Moving a script install to winget

- **Knowing it can:** for a script install with `winget.exe` found, the daily check also asks `WingetPackageVersions.ListAsync(PackageId)` and records whether winget-pkgs lists any stable version, in a new `UpdateCheckRecord.Checked` property (`= null` in older files, as the state-file records allow, `values-and-null.md`). `UpdateCheck.MoveOffered` is true for a script install with winget found, the check on and the package listed.
- **Saying so once:** the first check that finds the package listed announces `StatusMessage.WingetPackageFound` ("Cader is in winget now: press U to move this install to it."), never again once recorded.
- **The offer:** with the move offered, `U` always opens the dialogue, even with no newer release: a "Move to winget" button beside "Update now" (when a newer release is known) and "Later". Its text says winget will keep Cader up to date from then on and that settings and sessions stay.
- **The tab:** `MoveToWinget` effect, `MoveToWingetHandler`, `TabScripts.MoveToWinget`: `Wait-Process` on this Cader; `& <winget> install --id Source191.Cader --exact --source winget`; only when `$LASTEXITCODE` is 0, copy the installed `uninstall.ps1` to a temporary file, run it with `& <pwsh> -NoProfile -ExecutionPolicy Bypass -File <copy>`, remove the copy, then start the winget `cader` by the link's full path. A failed uninstall still starts the winget Cader, with a hint that the script copy is left and how to remove it; a failed winget install prints a hint that the script install is unchanged and starts nothing. Missing winget, pwsh or `uninstall.ps1` answers an outcome and opens no tab, as the update does.
- **Afterwards** the console runs from the winget folder, so it is a winget install and the move is not offered again. Windows Terminal's Cader profile icon points at the old folder until `cader setup-terminal` runs again; task 7.4 checks whether start-up already rewrites it and, if not, the tab's closing line says to run it.

### 9. Wording

- **`UpdateFailedHint`** splits: winget's stays; the script's says "the update failed. If it says Cader is running, quit every Cader that is still open, then press U in Cader again, or run the install command from the README."
- **`UpdateByHandOutcome`:** "This Cader was not installed by the install script, so it cannot update itself: press U and choose Release page to download <version>."
- **The move:** the button, the dialogue's lines, the announcement, the tab's title and its two hints.
- **Config and outcomes:** `CheckForUpdates`, `LastUpdateCheck` and `ToggleUpdateCheckOutcome` name GitHub's releases for a script or hand install and keep the winget community repository for a winget one; `Wording` takes the kind.

### 10. Documentation: which winget mentions change

- **README, all removed:** the "winget: awaiting approval" badge, the "Nearly here" banner, the `winget install` section and its text ("That brings Windows Terminal...", "winget picks the build...", "The one thing it cannot bring..."), "The user guide covers installing without winget", and the privacy line, which becomes "a daily, anonymous request to GitHub for Cader's newest release and that release's changelog". The prerequisites section says what the script checks and offers (decision 12), and links each one's own installer as the fallback.
- **`docs\user-guide.md`, changed:** Installing (lines 19 to 34: the script first; "What winget brings", "Upgrading", "Uninstalling", "Without winget" and "Previews" reworded for the script, with no winget line until the package is approved); the Check for updates row (line 131) and Privacy (line 196) name GitHub's releases.
- **`CONTRIBUTING.md`, changed:** "as winget would install it" (line 74) and "so `cader` still runs your winget install" (line 80) say "an installed release". **Stay:** the `winget install` lines for a contributor's own tools (lines 35 to 38, 101) and the CI and `publish.yml` lines (184, 188).
- **`MAINTAINING.md`, stay:** the whole winget section and table row are about publishing. **Added:** the release job attaches and attests both scripts, so a script change reaches users with the next stable release.
- **`Wording.GitNotFound`** keeps its `winget install --id Git.Git` hint: it is about installing git, not Cader.
- **Follow-up, not this change:** once the winget package is approved, the README puts winget first and the script second; the script stays for machines without winget or where it is blocked.

### 11. Overlap with the open stack

#393 changes `Wording.cs`, `README.md` and `docs\user-guide.md` (the `w` key), #392 `docs\user-guide.md` (polls), #394 `ConsoleComposition.cs` and `SharedParts.cs` (stall diagnostics). This change edits other lines of each (the update wording, the install sections, `OwnProcess` and the package versions' construction), so it is built after #395 merges or rebased once onto it, with no shared code.

### 12. Prerequisites, checked and offered before Cader

`Install-Cader` first runs `Test-CaderPrerequisites`, which answers each missing one; Cader's own install follows whatever happens.

- **The checks:** Windows Terminal by `Get-AppxPackage Microsoft.WindowsTerminal` or `wt.exe` on the PATH (Windows 11 22H2 and later ship it); PowerShell 7 by `pwsh.exe` on the PATH or under `$env:ProgramFiles\PowerShell\7`; git by `git.exe` on the PATH; Claude Code by `claude.exe` on the PATH or in `~\.local\bin`, and `claude --version` reading 2.1.309 or later (older counts as missing). Each check is a function the tests mock.
- **The offer:** one list of what is missing and how each will be installed, Claude Code included, then one `Read-Host` question, `Install them now? [Y/n]`. Yes installs each in turn; a failure is reported and the next goes on. Afterwards the session's `$env:Path` is read again from the user and machine PATH, so the checks and Cader's install see what was added.
- **How each is installed:** `winget install --id <id> --exact --source winget --accept-package-agreements --accept-source-agreements` by winget's full path, with ids `Microsoft.WindowsTerminal`, `Microsoft.PowerShell` and `Git.Git` (the three `winget.md` records in winget-pkgs; task 1.7 checks them with `winget show` on the day). Only Cader's own package awaits approval. Claude Code: its official installer, `irm https://claude.ai/install.ps1 | iex`, run in a child `powershell.exe -NoProfile -Command` so its own errors cannot stop this script, followed by adding `~\.local\bin` to the user PATH as the README does today.
- **Administrator rights:** Cader's own install never needs them, but git's and PowerShell 7's winget installers are machine-wide by default and raise a UAC prompt, so that part may need an administrator; the offer says so beside those two. Windows Terminal (an MSIX package) and Claude Code install for the user alone. Where winget offers a user-scope installer the script asks for it with `--scope user`: Git.Git's manifest is checked for one in task 1.7; Microsoft.PowerShell's MSI is machine-wide only, so a user without rights is told to ask an administrator or skip it.
- **When it cannot offer:** with no `winget.exe` on the PATH, when the user answers no, or when the session is not interactive (`[Environment]::UserInteractive` false or input redirected), it prints each missing prerequisite and its install command or page, then installs Cader. Nothing it prints there names a winget command when winget is missing.
- **Skipping the check:** `-SkipPrerequisites`, given as `& ([scriptblock]::Create((irm https://github.com/Source191/cader/releases/latest/download/install.ps1))) -SkipPrerequisites`, the simplest form that passes a parameter through the release link; no environment variable. The update tab always passes it: a running Cader already had them, and the tab must not stop on a question.

## Risks / Trade-offs

- [A prerequisite install raises UAC or fails mid-way] → each is reported and Cader's install goes on; the closing lines name what is still missing.
- [Claude Code's installer comes from the network inside this script] → the same command the README gives today, run in a child process, only after the user agrees.
- [The one-liners answer 404 until a stable release carries the scripts] → the change ships in a stable release soon after merging, and the README's install section is the last commit of the pull request.
- [The update runs the previous release's script] → accepted for never downloading code; a broken script is fixed by rerunning the README's one-liner.
- [Two installs, script and winget, both on the PATH] → the install warns when another `cader` comes first; the uninstall leaves the winget one; the move removes the script one.
- [Arm detection under emulation] → read from the registry, verified once on the `windows-11-arm` runner (task 1.6) and recorded in `windows.md`.
- [GitHub's anonymous rate limit, 60 requests an hour per address] → at most two requests a day per Cader (three for a script install with winget) and one per install.

## Owner's decisions (29 November 2026)

- **Uninstall and settings:** never deletes `%LOCALAPPDATA%\Cader`; names it and prints the `Remove-Item` line that would (decision 3).
- **Uninstall and Terminal profiles:** says to run `cader setup-terminal --remove` first; never runs it (decision 3).
- **GitHub releases check:** only script and hand installs read it (decision 6).
- **One-liner address:** both scripts are attached to each release and the one-liners use `releases/latest/download/`; the copies inside the zip stay for `U` (decision 4).
- **Release timing:** ship in a stable release soon after merging.
- **Prerequisites:** offered, asking once; git, PowerShell 7 and Windows Terminal through winget, Claude Code through its official installer, in the same prompt; skipped with `-SkipPrerequisites` through the scriptblock form; the README describes what the script checks and offers and links each prerequisite's own installer as the fallback (decision 12).
- **Moving to winget:** a script install's `U` offers the move once the package is listed and winget is on the PATH; the script install is removed only after winget's install succeeds (decision 8). The script stays; winget goes first in the README in a later change.
