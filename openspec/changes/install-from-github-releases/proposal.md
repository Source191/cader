## Why

The winget package (`Source191.Cader`) is still waiting for Microsoft's approval ([winget-pkgs#479528](https://github.com/microsoft/winget-pkgs/pull/479528)), so the README's `winget install Source191.Cader` finds nothing and the only other way in is to download a zip, extract it and edit the PATH by hand. The update path is winget only as well: the daily check reads winget-pkgs' manifest folders, which list no version yet, so a Cader installed any other way is never told of a release, and `U` runs `winget upgrade`, which fails for a program winget did not install.

**Implement with:** Opus 5.5 at high effort: two scripts that edit the user's PATH, replace a program folder and offer to install four prerequisites, run through `irm | iex` on two PowerShell editions, plus a second update source, two new update tabs (script update, move to winget) and the wording for each install kind, across the security rules for tab scripts.

## What Changes

- **`install.ps1`**, attached to every GitHub Release and run as `irm https://github.com/Source191/cader/releases/latest/download/install.ps1 | iex`, so users only ever run a released script: finds the newest stable release, picks the `win-arm64` zip on an Arm machine (falling back to `win-x64` when the release has none), downloads it to a temporary file, checks its SHA-256 against the release's digest, unblocks it, expands it into `%LOCALAPPDATA%\Programs\Cader` (replacing an older copy), adds that folder to the user PATH once and says what it installed. Running it again upgrades. No administrator rights for Cader itself; Windows PowerShell 5.1 and PowerShell 7. It refuses while a Cader from that folder runs.
- **Prerequisites:** before installing Cader, `install.ps1` checks for Windows Terminal, PowerShell 7, git and Claude Code 2.1.309 or later and, when any is missing, lists them and asks once whether to install them: the first three with `winget install --id <id> --exact --source winget` (their packages are in winget already; only Cader's awaits approval), Claude Code with its official installer, in the same prompt. When winget is missing, the user says no or the session is not interactive, it prints what is missing and how to install each, then installs Cader anyway. `-SkipPrerequisites`, given through `& ([scriptblock]::Create((irm <url>))) -SkipPrerequisites`, skips the check; the update tabs always pass it.
- **`uninstall.ps1`**, attached and run the same way: removes `%LOCALAPPDATA%\Programs\Cader` and its user PATH entry, says nothing is installed when nothing is, never touches a winget install, `%LOCALAPPDATA%\Cader` or Windows Terminal, names the settings folder with the `Remove-Item` line that would delete it, and says to run `cader setup-terminal --remove` first.
- **Pester tests** for both in `test\Scripts`, with no network and a temporary folder for `%LOCALAPPDATA%`, the release lookup, the download, the PATH, the process check and every prerequisite installer behind functions the tests replace; one fact runs the install under Windows PowerShell 5.1.
- **Release zips carry `install.ps1` and `uninstall.ps1`,** so `U` runs the scripts that were installed with the program.
- **Cader knows how it was installed** from the folder it runs from: by the script, by winget, or by hand.
- **The update check reads GitHub releases** (`releases/latest`) for a script or hand install; a winget install still reads winget-pkgs. The release notes still come from the changelog at the release's tag.
- **`U` on a script install** opens the update tab, which waits for this Cader to exit, runs the installed `install.ps1` by PowerShell's full path and starts the new version only when it succeeded. A hand install is pointed at the release page.
- **Moving to winget once it is approved:** when a script install's check finds Cader's package in the winget community repository and winget is on the PATH, `U` offers to move to winget: a tab waits for this Cader to exit, runs `winget install --id Source191.Cader --exact --source winget`, and only when that succeeds runs the installed `uninstall.ps1` (settings and state kept) and starts the winget `cader`. A failed winget install leaves the script install as it was.
- **README:** an install and an uninstall section using the one-liners, saying what the script checks for and offers to install (and that git's and PowerShell 7's installers may ask for an administrator), with each prerequisite's own installer linked as the fallback, and every mention of winget removed until the package is approved; the user guide and CONTRIBUTING follow.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `installation`: stable releases install, upgrade and uninstall with scripts attached to each GitHub Release; the zip carries them; the README names no winget.
- `tool-updates`: the check and the update key follow how Cader was installed, and a script install can move to winget once the package is approved.

## Delivery

- **Order:** not part of the stack in `openspec\implementation-plan.md`. It touches `Wording.cs`, `README.md` and `docs\user-guide.md` (#393, #392), `ConsoleComposition.cs` and `SharedParts.cs` (#394) and the `Version` line (all five), each only beside their changes, so it builds once #395 has merged, or is rebased onto it.
- **Release:** it should ship in a stable release soon after merging. Until a stable release carries the scripts, `releases/latest/download/install.ps1` answers 404, and `releases/latest` is 0.21.1, which still checks winget-pkgs and upgrades with winget.
- **Together:** one pull request; the scripts, the update path and the README go live together.
- **Follow-up, not part of this change:** once the winget package is approved, the README puts winget first and the script second. The script stays for machines without winget or where it is blocked.

## Out of scope

- Upgrading a prerequisite that is present but older than Cader needs, other than Claude Code (Cader's own start-up checks already say when one is too old).
- Previews: the script installs stable releases only; previews stay with `tools\install-local.ps1 -FromArtifact`.
- Signing the scripts or the executable, and verifying the attestation inside the script (`gh` is not a prerequisite).
- Moving a winget install to a script install, and moving a hand install anywhere.
- Changes to winget packaging and `publish.yml`, which stay for when the package is approved.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- New: `install.ps1`, `uninstall.ps1`, `test\Scripts\Install.Tests.ps1`, `test\Scripts\Uninstall.Tests.ps1`, a Windows PowerShell 5.1 harness under `test\Scripts\fixtures`.
- `.github\workflows\pipeline.yml`'s release job (attach and attest both scripts); `src\Source191.Cader\Source191.Cader.csproj` (copy both scripts to the output); `.github\scripts\Compress-WingetBuild.ps1` and its tests (the zip's expected files).
- `Domain`: `InstallKind`. `Application`: `InstallKinds` (the rule), `UpdateSources`, `UpdateCheck` (whether winget lists the package, for a script install), `StartUpdateHandler`, a move-to-winget effect and handler, `TabScripts.ScriptUpdate` and `TabScripts.MoveToWinget`, `OwnProcess`, the outcomes for a hand install and a move, `Wording` and `WordingOfConfig`/`WordingOfOutcomes` for each kind; the update-check record gains whether winget lists the package.
- `Adapters\Packages`: `GitHubReleaseVersions`, and the changelog read shared with `WingetPackageVersions`.
- `Tui`: the move offer in `DialogEffects` and `WhatsNewDialog`.
- `Composition`: the install kind from `ProgramFolder.Of` and the folder roots; the update source chosen by `UpdateSources`.
- `README.md`, `docs\user-guide.md`, `CONTRIBUTING.md`, `MAINTAINING.md`; `.claude\rules\security.md`, `windows.md`, `winget.md`; `src\Source191.Cader.Infrastructure\README.md`, `src\Source191.Cader\README.md`.
- `CHANGELOG.md` and `Version`.
- **Implement with:** Opus 5.5 at high effort (reason above).
