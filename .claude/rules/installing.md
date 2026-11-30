---
paths:
  - "install.ps1"
  - "test/Scripts/Install*"
  - "test/Scripts/Uninstall*"
  - "test/Scripts/Copies*"
  - "test/Scripts/fixtures/**"
  - "**/InstallKind*.cs"
  - "**/InstalledCop*.cs"
  - "**/UpdateChannel*.cs"
  - "**/UpdateSource*.cs"
  - "**/UpdateCheck*.cs"
  - "**/StartUpdateHandler*.cs"
  - "**/GitHubReleaseVersions*.cs"
  - "**/ReleaseChangelog*.cs"
  - "**/TabScripts*.cs"
  - "**/OwnProcess.cs"
  - ".github/workflows/pipeline.yml"
---

# Installing and updating

How Cader is installed, how it tells which way, and what the update check and `U` do for each. The winget facts are in `winget.md`; the probes behind these are in `docs\verified-facts\installing.md`.

## The install script

- **Where they ship:** `install.ps1` at the root is attached to every GitHub Release (`pipeline.yml`'s release job, attested like the zips) and copied into the zip (`Source191.Cader.csproj`, held by `Compress-WingetBuild.ps1`). The README's one-liners use `releases/latest/download/install.ps1`, so a user only ever runs a released script. **It uninstalls with `-Uninstall`,** a parameter set of its own, so install switches beside it fail before anything runs; under `iex` no set is named, which is the install.
- **Never run it for real** from a session or a test: every network, PATH, process, winget and Claude Code installer call is a function the tests mock, and `%LOCALAPPDATA%` is a `TestDrive` folder.
- **The guard:** it ends `if ($MyInvocation.InvocationName -ne '.')`. `InvocationName` is empty under `irm | iex` at a prompt in both editions, the path under `-File` and `&` for a scriptblock (29 November 2026, pwsh 7.7.0, Windows PowerShell 5.1). Tests dot-source the script; Pester runs an `It` block dot-sourced too, so `iex` cannot be tested inside one.
- **Mocks win:** a Pester mock is an alias, so it beats a function a scriptblock defines; that is how `-SkipPrerequisites` and `-RemoveSettings` are tested through `& ([scriptblock]::Create(...))` (29 November 2026, Pester 6.2.0).
- **Both editions:** ASCII only (5.1 reads a file without a BOM as ANSI); 5.1 writes a JSON array from `Invoke-RestMethod` as one object, so the release list is unrolled through the pipeline; preferences are set inside the entry functions, so `iex` leaves the session's; never `exit`. `Install.Tests.ps1` runs `test\Scripts\fixtures\Install-Under51.ps1` under `powershell.exe`.
- **The PATH** is read raw and written as `ExpandString` (`Get-CaderUserPath`, `Set-CaderUserPath`), so `%USERPROFILE%` entries stay unexpanded; an entry matches expanded, without a trailing backslash, in any case.
- **The digest:** a download whose release gives no SHA-256, or another, changes nothing.
- **Optional tools:** `gh` and `az` (with its azure-devops extension) are asked about one by one after the prerequisites, No by default, never as dependencies: each serves one host, and winget has no optional dependency.
- **The swap:** the zip is expanded into `Cader.new`, `update-channel.txt` (`stable`, or `preview` after `-Prerelease`) is written there, the old folder is renamed to `Cader.old` (which fails cleanly while a file is in use) and the new one into place.
- **The uninstall** deletes only the files Cader writes in `%LOCALAPPDATA%\Cader`, named in `Remove-CaderSettings` (`SourceConventionsShould.RemoveEveryStateFileOnUninstall` holds it to `JsonFileStore`), never `local`, and first runs the installed copy's `cader setup-terminal --remove --yes` by its full path.

## How Cader tells (`InstallKinds`, `UpdateChannels`)

- **Local build:** the program folder is `%LOCALAPPDATA%\Cader\local` or the version's prerelease starts `local`; channel `Local`, never checks, and `U` says to rerun `tools\install-local.ps1` (`UpdateStatus.LocalBuild`).
- **Script:** `%LOCALAPPDATA%\Programs\Cader`; its channel from `update-channel.txt`, stable when missing or unreadable.
- **Winget:** inside `%LOCALAPPDATA%\Microsoft\WinGet\Packages` or `%ProgramFiles%\WinGet\Packages`, read through `ProgramFolder.Of`, which follows the link. **By hand:** anything else.

## The update check and `U`

- **The source** (`UpdateSources`): a winget install asks winget-pkgs (`WingetPackageVersions`), every other kind GitHub (`GitHubReleaseVersions`: `releases/latest` on the stable channel, `releases?per_page=30` on the preview one). Both use `GitHubClient` and read the notes through `ReleaseChangelog`.
- **The check:** `UpdateCheck` is started by `ScreenLoop` on a pool thread as the console opens, never awaited (a fault is only logged), at most once a day; `UpdateCheckRule` takes the channel, so only the preview channel checks a prerelease or offers one.
- **A running `cader.exe` locks its own files** (`winget.md`), so `U` updates from a tab of its own and Cader quits once it is open. Winget: `TabScripts.Update` (`Wait-Process` on this Cader, `winget upgrade --id Source191.Cader --exact --source winget` by winget's full path, a fresh Cader tab only on exit 0); no winget is `WingetMissingOutcome`.
- **Script:** `TabScripts.ScriptUpdate`: `Wait-Process`, the installed `install.ps1` copied to a temporary file (the install swaps the folder it sits in) and run by pwsh's full path with `-NoProfile -ExecutionPolicy Bypass -File <copy> -SkipPrerequisites`, and `-Prerelease` on the preview channel, a fresh Cader tab only on exit 0. No pwsh or no `install.ps1` as the key is pressed is `UpdateByHandOutcome`, as a hand install is.
- **The fresh tab:** the update tab's own `--title`, `--tabColor` and `--suppressApplicationTitle` would block Cader's title and colour, so on success it runs `IWindowsTerminal.ConsoleTab` (wt by full path: the Cader profile while it starts this copy, `ITerminalFragment.ConsoleProgram` and `ProgramFolder.AreOneProgram`, else `cader.exe`, neither with a title or colour) and `exit`s. wt.exe is a GUI-subsystem program (PE subsystem 2, 30 November 2026, Windows Terminal 1.25.3131.0), so PowerShell neither waits for it nor sets `$LASTEXITCODE`: there is no fallback.
- **Notes before an update:** a prerelease's are its changelog's Unreleased entries that the running copy's own changelog (`UpdateCheck.OwnNotes`, read once a prerelease is offered) lacks, matched on heading and text (`ReleaseNotes.PreviewSection`, `SelfUpdate.Decide`).
- **Copies** are found by folder, in `install.ps1`'s `Get-CaderCopies` and `Application\InstalledCopies` alike (keep them in step): the script's, `Source191.Cader_*` under both WinGet `Packages` folders, `Cader\local`, and any other `cader.exe` on the PATH, winget's `Links` left out. A first install beside a winget copy stops; an update only warns, so `U` works. `-Uninstall` asks once about removing them all, winget's through winget and first; the profiles go with the last copy or the one they start.
- **Cader never suggests switching install method;** switching is by hand (`install.ps1 -Uninstall`, then `winget install`).
