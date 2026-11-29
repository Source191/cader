## Context

Every stable GitHub Release carries `cader_<version>_win-x64.zip` and, from 0.22.0, `cader_<version>_win-arm64.zip`; `releases/latest` is the newest stable one (0.21.1 on 29 November 2026, x64 only), and each asset's `digest` is its `sha256:`. The zip is flat: `cader.exe`, `libonigwrap.dll`, `CHANGELOG.md`, `logo.ico`, `THIRD-PARTY-NOTICES.txt` (`Compress-WingetBuild.ps1`).

The update path today: `UpdateCheck` asks `IPackageVersions.ListAsync` (`WingetPackageVersions`, winget-pkgs' version folders) at most once a day and `NotesAsync` (the changelog at `v<version>`) for a newer one; `U` raises `StartUpdate`, whose handler opens `TabScripts.Update` (wait for this Cader, `winget upgrade --id Source191.Cader --exact --source winget`, start Cader only on exit 0) or answers `WingetMissingOutcome`. `SharedParts` resolves the program's real folder with `ProgramFolder.Of`, following winget's link.

## Goals / Non-Goals

**Goals:** a one-line install, upgrade and uninstall with no administrator rights for Cader itself, offering the prerequisites that are missing; a script install told of releases and updated by `U`; no winget in the README until the package is approved.

**Non-Goals:** previews through the script, signing, migrating between install kinds, changing winget packaging.

## Decisions

### 1. The scripts are functions with a guarded entry point

Each script defines its work as functions (`Install-Cader` and `Uninstall-Cader`, with `Get-CaderRelease`, `Save-CaderZip`, `Get-UserPath`, `Set-UserPath`, `Get-CaderProcess` beneath) and ends with `if ($MyInvocation.InvocationName -ne '.') { Install-Cader }`. Run through `irm | iex` or with `-File`, it installs; dot-sourced by a test, it only defines the functions, which Pester's `Mock` then replaces. `Install-Cader` takes `-LocalAppData` (default `[Environment]::GetFolderPath('LocalApplicationData')`) and `-Architecture`, so a test points both at `TestDrive` and a fixed value.

- **Never `exit`:** under `iex` it would close the user's window. A failure is a terminating error with a plain sentence, so `iex` shows it and the window stays, and `pwsh -File` exits 1, which the update tab reads.
- **Both editions:** cmdlets and syntax that Windows PowerShell 5.1 has: `Invoke-RestMethod` and `Invoke-WebRequest -UseBasicParsing`, `Expand-Archive`, `Get-FileHash`, `Unblock-File`; TLS 1.2 added to `[Net.ServicePointManager]::SecurityProtocol`; `$ProgressPreference = 'SilentlyContinue'` while downloading (5.1's progress bar slows a 40 MB download many times over), restored after.
- **Constrained Language Mode:** when `$ExecutionContext.SessionState.LanguageMode` is not `FullLanguage`, nothing is changed and the error names the release page and the three manual steps (download, extract, add to PATH).

### 2. What `install.ps1` does, in order

1. **Release:** `GET https://api.github.com/repos/Source191/cader/releases/latest` with a `User-Agent`; a 404 (no stable release), a rate limit or no matching asset stops with a sentence naming the release page.
2. **Architecture:** the native one, read from `HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment` `PROCESSOR_ARCHITECTURE` (`ARM64` or `AMD64`), because an x64 PowerShell under emulation on Arm answers x64 for its own process. On Arm it takes `cader_<version>_win-arm64.zip`, or `win-x64` with a line saying it runs under emulation when the release has none.
3. **Running Cader:** any `cader` process whose `Path` is inside the install folder stops the install with its ids and "quit Cader and run this again" (files in use). It never ends one, unlike `tools\install-local.ps1`: a user's console is theirs, and the update tab has already waited for its own.
4. **Download:** to a new file under `[IO.Path]::GetTempPath()`; when the asset has a `digest`, the file's SHA-256 must match it, else it stops. `Unblock-File` before expanding, so no extracted file carries the mark of the web.
5. **Replace:** expand into `Programs\Cader.new` beside the install folder, check it holds `cader.exe`, then remove the old folder and rename the new one into place, so a failed download or expansion leaves the old copy working. The temporary zip and a left-over `Cader.new` are removed.
6. **PATH:** the user PATH is read raw (`(Get-Item HKCU:\Environment).GetValue('Path', '', 'DoNotExpandEnvironmentNames')`) and written back as `ExpandString`, so its `%USERPROFILE%`-style entries survive (`[Environment]::SetEnvironmentVariable` would expand them); the folder is added only when no entry, expanded and without a trailing backslash, equals it (`OrdinalIgnoreCase`). Then `WM_SETTINGCHANGE` is broadcast and the folder is added to this session's `$env:Path`, so `cader` works in the same window. Never the machine PATH.
7. **Says what it did:** "Installed Cader 0.22.0 (win-arm64) in C:\Users\me\AppData\Local\Programs\Cader", "replacing 0.21.1" when there was one (read from the old `cader.exe`'s product version), the PATH line when it added one, and a warning when `Get-Command cader` still resolves elsewhere (a winget link or an old dotnet tool shim first on the PATH).

**Scripts blocked:** `irm | iex` is not subject to the execution policy (it runs no script file), so the policy cannot block the one-liner; Constrained Language Mode is handled above. For a downloaded copy, the README's one-liner is the documented way, and the update tab passes `-ExecutionPolicy Bypass`, which only a Group Policy setting overrides; the tab then shows PowerShell's refusal and the hint.

### 3. `uninstall.ps1`

Refuses while a Cader runs from the folder, as the install does; removes `%LOCALAPPDATA%\Programs\Cader` and every user PATH entry equal to it (the same comparison), keeping the others raw; says what it removed, or "Cader is not installed in <folder>; nothing to remove" and succeeds. It never touches `%LOCALAPPDATA%\Cader` (settings, state, the log), a winget package folder or link, or Windows Terminal; it ends by naming the settings folder and saying it was kept (see Open Questions).

### 4. The zip carries `install.ps1`

`Source191.Cader.csproj` copies the root `install.ps1` to the output beside `CHANGELOG.md`, and `Compress-WingetBuild.ps1` expects it, so every release's zip, attested with it, holds the script that installed it. The update tab runs that copy: Cader never downloads code to run. The trade-off: a fix to the script reaches an update one release late, since the update runs the previous release's copy.

### 5. Install kind from the program folder

`Domain\InstallKind` is `Script`, `Winget` or `ByHand`; `Application\InstallKinds.Of(FolderPath program, FolderPath localAppData, FolderPath programFiles)` answers `Script` when the program folder (from `ProgramFolder.Of`) is `<localAppData>\Programs\Cader`, `Winget` when it is inside `<localAppData>\Microsoft\WinGet\Packages` or `<programFiles>\WinGet\Packages`, and `ByHand` otherwise (a zip extracted anywhere else, a local build). Comparisons are `OrdinalIgnoreCase` on full paths. The composition passes the real folders; tests pass `C:\Users\me` fixtures.

### 6. The update source by install kind

`Application\UpdateSources.For(InstallKind)` answers which `IPackageVersions` the composition builds: `GitHubReleases` for `Script` and `ByHand`, `WingetCommunity` for `Winget` (see Open Questions). `Adapters\Packages\GitHubReleaseVersions` asks `releases/latest` (one anonymous request, 3 seconds, the `Cader/<version>` user agent) and lists its `tag_name` without the leading `v` when it parses as a stable `ReleaseVersion` and the release is not a draft or prerelease; anything else is `NothingLearned`. `NotesAsync` moves from `WingetPackageVersions` into a `ReleaseChangelog` both adapters use, unchanged. `UpdateCheck` is unchanged: it already takes any `IPackageVersions`. The update-check record does not say which source wrote it; a machine that changes install kind follows the old answer for at most a day.

### 7. `U` by install kind

`OwnProcess` gains the `InstallKind`, the install script's path (the program folder's `install.ps1`) and PowerShell's `ProgramLocation` (the one `WindowsTerminal` already uses). `StartUpdateHandler` switches over the kind with no discard:

- **Winget:** as today, `TabScripts.Update` or `WingetMissingOutcome`.
- **Script:** `TabScripts.ScriptUpdate`, or `UpdateByHandOutcome` when the script is missing from the folder or PowerShell is not found. The tab: `Wait-Process` on this Cader's id; copy the installed `install.ps1` to a new temporary file (the install replaces the folder it sits in); `& <pwsh> -NoProfile -ExecutionPolicy Bypass -File <copy> -SkipPrerequisites`; remove the copy; start `cader.exe` by its full path only when `$LASTEXITCODE` is 0, else the script-install hint. Every path goes through `PowerShellScript.Quote`; the script's text is never read or interpolated; the tab reaches `wt.exe` Base64-encoded as every tab does (`security.md`).
- **ByHand:** `UpdateByHandOutcome`: no tab, the console stays, the status line says to press `U` and choose Release page.

The What's new dialogue is unchanged for all three.

### 8. Wording

- **`UpdateFailedHint`** splits: winget's stays; the script's says "the update failed. If it says Cader is running, quit every Cader that is still open, then press U in Cader again, or run the install command from the README."
- **`UpdateByHandOutcome`:** "This Cader was not installed by the install script, so it cannot update itself: press U and choose Release page to download <version>."
- **Config and outcomes:** `CheckForUpdates`, `LastUpdateCheck` and `ToggleUpdateCheckOutcome` name GitHub's releases for a script or hand install and keep the winget community repository for a winget one; `Wording` takes the kind.

### 9. Documentation: which winget mentions change

- **README, all removed:** the "winget: awaiting approval" badge, the "Nearly here" banner, the `winget install` section and its text ("That brings Windows Terminal...", "winget picks the build...", "The one thing it cannot bring..."), "The user guide covers installing without winget", and the privacy line, which becomes "a daily, anonymous request to GitHub for Cader's newest release and that release's changelog". The prerequisites section says what the script checks and offers (decision 11), with each one's own install page for doing it by hand.
- **`docs\user-guide.md`, changed:** Installing (lines 19 to 34: the script first; "What winget brings", "Upgrading", "Uninstalling", "Without winget" and "Previews" reworded for the script, with no winget line until the package is approved); the Check for updates row (line 131) and Privacy (line 196) name GitHub's releases.
- **`CONTRIBUTING.md`, changed:** "as winget would install it" (line 74) and "so `cader` still runs your winget install" (line 80) say "an installed release". **Stay:** the `winget install` lines for a contributor's own tools (lines 35 to 38, 101) and the CI and `publish.yml` lines (184, 188).
- **`MAINTAINING.md`, stay:** the whole winget section and table row are about publishing. **Added:** one line that `install.ps1` on `main` is live for every new install the moment it merges, so it changes only with its Pester tests green.
- **`Wording.GitNotFound`** keeps its `winget install --id Git.Git` hint: it is about installing git, not Cader.

### 10. Overlap with the open stack

#393 changes `Wording.cs`, `README.md` and `docs\user-guide.md` (the `w` key), #392 `docs\user-guide.md` (polls), #394 `ConsoleComposition.cs` and `SharedParts.cs` (stall diagnostics). This change edits other lines of each (the update wording, the install sections, `OwnProcess` and the package versions' construction), so it is built after #395 merges or rebased once onto it, with no shared code.

### 11. Prerequisites, checked and offered before Cader

`Install-Cader` first runs `Test-CaderPrerequisites`, which answers each missing one; Cader's own install follows whatever happens.

- **The checks:** Windows Terminal by `Get-AppxPackage Microsoft.WindowsTerminal` or `wt.exe` on the PATH (Windows 11 22H2 and later ship it); PowerShell 7 by `pwsh.exe` on the PATH or under `$env:ProgramFiles\PowerShell\7`; git by `git.exe` on the PATH; Claude Code by `claude.exe` on the PATH or in `~\.local\bin`, and `claude --version` reading 2.1.309 or later (older counts as missing). Each check is a function the tests mock.
- **The offer:** one list of what is missing and how each will be installed, then one `Read-Host` question, `Install them now? [Y/n]`. Yes installs each in turn; a failure is reported and the next goes on. Afterwards the session's `$env:Path` is read again from the user and machine PATH, so the checks and Cader's install see what was added.
- **How each is installed:** `winget install --id <id> --exact --source winget --accept-package-agreements --accept-source-agreements` by winget's full path, with ids `Microsoft.WindowsTerminal`, `Microsoft.PowerShell` and `Git.Git` (the three `winget.md` records in winget-pkgs; task 1.7 checks them with `winget show` on the day). Only Cader's own package awaits approval. Claude Code: its official installer, `irm https://claude.ai/install.ps1 | iex`, run in a child `powershell.exe -NoProfile -Command` so its own errors cannot stop this script, followed by adding `~\.local\bin` to the user PATH as the README does today. Alternative: print that command and let the user run it.
- **Administrator rights:** Cader's own install never needs them, but git's and PowerShell 7's winget installers are machine-wide by default and raise a UAC prompt, so that part may need an administrator; the offer says so beside those two. Windows Terminal (an MSIX package) and Claude Code install for the user alone. Where winget offers a user-scope installer the script asks for it with `--scope user`: Git.Git's manifest is checked for one in task 1.7; Microsoft.PowerShell's MSI is machine-wide only, so a user without rights is told to ask an administrator or skip it.
- **When it cannot offer:** with no `winget.exe` on the PATH, when the user answers no, or when the session is not interactive (`[Environment]::UserInteractive` false or input redirected), it prints each missing prerequisite and its install command or page, then installs Cader. Nothing it prints there names a winget command when winget is missing.
- **Skipping the check:** `install.ps1` opens with `param([switch] $SkipPrerequisites)`, passed to `Install-Cader`. Because `irm | iex` passes no parameters, a user gives it as `& ([scriptblock]::Create((irm https://raw.githubusercontent.com/Source191/cader/main/install.ps1))) -SkipPrerequisites`, or sets `$env:CADER_SKIP_PREREQUISITES = '1'` before the one-liner, which the script also reads. The update tab always passes `-SkipPrerequisites`: a running Cader already had them, and the tab must not stop on a question.
- **The README:** says the script checks for the four, lists what it offers to install and that git's and PowerShell 7's installers may ask for an administrator, without naming winget (see Open Questions).

## Risks / Trade-offs

- [A prerequisite install raises UAC or fails mid-way] → each is reported and Cader's install goes on; the closing lines name what is still missing.
- [Running Claude Code's installer from the network inside this script] → it is the same command the README gives today, run in a child process; the owner may prefer printing it (Open Questions).

- [`install.ps1` on `main` is live at merge] → Pester tests and the 5.1 harness run in CI on every pull request that touches it; MAINTAINING says so.
- [The update runs the previous release's script] → accepted for never downloading code; a broken script is fixed by rerunning the README's one-liner.
- [Two installs, script and winget, both on the PATH] → the install warns when another `cader` comes first; the uninstall leaves the winget one.
- [Arm detection under emulation] → read from the registry, verified once on the `windows-11-arm` runner (task 1.6) and recorded in `windows.md`.
- [GitHub's anonymous rate limit, 60 requests an hour per address] → one request a day per Cader and one per install.

## Open Questions

- **Uninstall and settings:** recommended: never remove `%LOCALAPPDATA%\Cader`, and print its path and the one `Remove-Item` line that would; the alternative is a `Read-Host` question, which `irm | iex` can ask but which leaves no safe default for an unattended run.
- **Uninstall and Windows Terminal profiles:** recommended: say to run `cader setup-terminal --remove` before uninstalling, rather than running it from the script.
- **Which installs read GitHub releases:** recommended: script and hand installs only, so nothing changes when winget approves; the alternative is every install until approval, which offers a winget install a release `winget upgrade` cannot yet find.
- **The one-liner's address:** as asked, `raw.githubusercontent.com/Source191/cader/main/install.ps1`; the alternative is attaching `install.ps1` to each release and using `github.com/Source191/cader/releases/latest/download/install.ps1`, so a new install only ever runs a released script.
- **Offer the prerequisites or only report them:** recommended: offer, asking once; the alternative only lists what is missing and how to install it.
- **Install Claude Code or only point at it:** recommended: run its official installer when the user agrees; the alternative prints `irm https://claude.ai/install.ps1 | iex` and the PATH line.
- **A switch to skip the check:** recommended: `-SkipPrerequisites` through the scriptblock form, with `CADER_SKIP_PREREQUISITES` for the plain one-liner; the alternative is the variable alone, or no switch.
- **The README and winget for the prerequisites:** recommended: describe what the script offers without naming winget; the alternative names winget as the way the prerequisites are installed, an exception to the no-winget rule.
