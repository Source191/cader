## Why

The winget package (`Source191.Cader`) is still waiting for Microsoft's approval ([winget-pkgs#479528](https://github.com/microsoft/winget-pkgs/pull/479528)), so the README's `winget install Source191.Cader` finds nothing and the only other way in is to download a zip, extract it and edit the PATH by hand. The update path is winget only as well: the daily check reads winget-pkgs' manifest folders, which list no version yet, so a Cader installed any other way is never told of a release, and `U` runs `winget upgrade`, which fails for a program winget did not install.

**Implement with:** Opus 5.5 at high effort: two scripts that edit the user's PATH, replace a program folder, offer to install four prerequisites and remove settings on request, run through `irm | iex` on two PowerShell editions, plus a second update source, a preview channel, a script update tab and the wording for each install kind, across the security rules for tab scripts.

## What Changes

- **`install.ps1`**, attached to every GitHub Release and run as `irm https://github.com/Source191/cader/releases/latest/download/install.ps1 | iex`, so users only ever run a released script: finds the newest stable release, picks the `win-arm64` zip on an Arm machine (falling back to `win-x64` when the release has none), downloads it to a temporary file, checks its SHA-256 against the release's digest, unblocks it, expands it into a staging folder beside `%LOCALAPPDATA%\Programs\Cader` and moves it into place (replacing an older copy), adds that folder to the user PATH once and says what it installed. Running it again upgrades. No administrator rights for Cader itself; Windows PowerShell 5.1 and PowerShell 7. It refuses while a Cader from that folder runs.
- **Prerequisites:** before installing Cader, `install.ps1` checks for Windows Terminal, PowerShell 7, git and Claude Code 2.1.309 or later and, when any is missing, lists them and asks once whether to install them: the first three with `winget install --id <id> --exact --source winget` (their packages are in winget already; only Cader's awaits approval), Claude Code with its official installer, in the same prompt. When winget is missing, the user says no or the session is not interactive, it prints what is missing and how to install each, then installs Cader anyway. `-SkipPrerequisites`, given through `& ([scriptblock]::Create((irm <url>))) -SkipPrerequisites`, skips the check; the update tab always passes it.
- **Previews for the owner:** `-Prerelease` installs the newest release including previews. The install records its channel in `update-channel.txt` in the install folder, and a script install on the preview channel has its update check and `U` follow previews. It is documented in `MAINTAINING.md` only, never in the README or the user guide.
- **`uninstall.ps1`**, attached and run the same way: refuses while a Cader runs from the folder, asks once "Also remove your settings and history?" (default No; no question in a non-interactive session, which keeps them; `-RemoveSettings` says yes), runs the installed `cader setup-terminal --remove --yes` by its full path (saying so and carrying on when that copy is missing or fails), then removes `%LOCALAPPDATA%\Programs\Cader` and its user PATH entry. Removing settings deletes only Cader's own files in `%LOCALAPPDATA%\Cader`, never the `local` folder of local builds. It says nothing is installed when nothing is, and never touches a winget install.
- **Pester tests** for both in `test\Scripts`, with no network and a temporary folder for `%LOCALAPPDATA%`, the release lookup, the download, the PATH, the process check, `cader setup-terminal --remove` and every prerequisite installer behind functions the tests replace; one fact runs the install under Windows PowerShell 5.1.
- **Release zips carry `install.ps1` and `uninstall.ps1`,** so `U` runs the script that was installed with the program.
- **Cader knows how it was installed** from the folder it runs from and its version: by winget, by the script, as a local build (`tools\install-local.ps1`) or by hand.
- **The update check follows the install:** a winget install still reads winget-pkgs; a script or hand install reads GitHub's latest stable release, and a script install on the preview channel the newest release including previews; a local build never checks. The release notes still come from the changelog at the release's tag.
- **`U` by install kind:** on a script install it opens the update tab, which waits for this Cader to exit, runs the installed `install.ps1` by PowerShell's full path and starts the new version only when it succeeded. A hand install is pointed at the release page; a local build is told to rerun `tools\install-local.ps1`.
- **README:** an install and an uninstall section using the one-liners, saying what the script checks for and offers to install (and that git's and PowerShell 7's installers may ask for an administrator), with each prerequisite's own installer linked as the fallback, and every mention of winget removed; the user guide, CONTRIBUTING and MAINTAINING follow.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `installation`: stable releases install, upgrade and uninstall with scripts attached to each GitHub Release; previews install on request; the zip carries the scripts; the README names no winget.
- `tool-updates`: the check and the update key follow how Cader was installed and the channel a script install follows.

## Delivery

- **Order:** step 9b of `openspec\implementation-plan.md`, stacked on step 9a.
- **Release:** it should ship in a stable release soon after merging. Until a stable release carries the scripts, `releases/latest/download/install.ps1` answers 404, and `releases/latest` is 0.21.1, which still checks winget-pkgs and upgrades with winget.
- **Together:** one pull request; the scripts, the update path and the README go live together.
- **Follow-up, not part of this change:** once the winget package is approved, the README offers winget as the second way to install, says it may lag behind GitHub releases and that the install script gets new releases soonest, and describes switching by hand: `uninstall.ps1`, then `winget install`.

## Out of scope

- Upgrading a prerequisite that is present but older than Cader needs, other than Claude Code (Cader's own start-up checks already say when one is too old).
- Recommending previews to users: `-Prerelease` is for the owner and is documented only in `MAINTAINING.md`.
- Signing the scripts or the executable, and verifying the attestation inside the script (`gh` is not a prerequisite).
- Any move between install kinds: Cader never suggests switching install method; switching is by hand.
- Changes to winget packaging and `publish.yml`, which stay for when the package is approved.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- New: `install.ps1`, `uninstall.ps1`, `test\Scripts\Install.Tests.ps1`, `test\Scripts\Uninstall.Tests.ps1`, a shared test helper and a Windows PowerShell 5.1 harness under `test\Scripts\fixtures`.
- `.github\workflows\pipeline.yml`'s release job (attach and attest both scripts); `src\Source191.Cader\Source191.Cader.csproj` (copy both scripts to the output); `.github\scripts\Compress-WingetBuild.ps1` and its tests (the zip's expected files).
- `Domain`: `InstallKind`, `UpdateChannel`, `UpdateCheckRule` by channel, `UpdateStatus.LocalBuild`. `Application`: `InstallKinds`, `UpdateChannels`, `UpdateSources`, `UpdateCheck` (the channel), `StartUpdateHandler`, `TabScripts.ScriptUpdate`, `OwnProcess`, `UpdateByHandOutcome`, `SelfUpdate`, `StatusMessage.LocalBuild` and `Wording`.
- `Adapters\Packages`: `GitHubReleaseVersions`, and `ReleaseChangelog`, the changelog read shared with `WingetPackageVersions`.
- `Composition`: the install kind from `ProgramFolder.Of`, the version and the folder roots; the channel; the update source chosen by `UpdateSources`; `SceneHost` follows.
- `README.md`, `docs\user-guide.md`, `CONTRIBUTING.md`, `MAINTAINING.md`; `.claude\rules\installing.md` (new, with `docs\verified-facts\installing.md`), `security.md`, `windows.md`, `winget.md` and `CLAUDE.md`'s list of rules; `src\Source191.Cader.Infrastructure\README.md`, `src\Source191.Cader\README.md`.
- `CHANGELOG.md` and `Version`.
