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
  - "**/OwnProcess.cs"
  - ".github/workflows/pipeline.yml"
---

# Installing

How Cader is installed and how it tells which way; the update check and `U` are in `updating.md`. The winget facts are in `winget.md`; the probes behind these are in `docs\verified-facts\installing.md`.

## The install script

- **Where they ship:** `install.ps1` at the root is attached to every GitHub Release (`pipeline.yml`'s release job, attested like the zips) and copied into the zip (`Source191.Cader.csproj`, held by `Compress-WingetBuild.ps1`). The README's one-liners use `releases/latest/download/install.ps1`, so a user only ever runs a released script. **It uninstalls with `-Uninstall`,** a parameter set of its own, so install switches beside it fail before anything runs; under `iex` no set is named, which is the install.
- **Never run it for real** from a session or a test: every network, PATH, process, winget and Claude Code installer call is a function the tests mock, and `%LOCALAPPDATA%` is a `TestDrive` folder.
- **The guard:** it ends `if ($MyInvocation.InvocationName -ne '.')`. `InvocationName` is empty under `irm | iex` at a prompt in both editions, the path under `-File` and `&` for a scriptblock (29 November 2026, pwsh 7.7.0, Windows PowerShell 5.1). Tests dot-source the script; Pester runs an `It` block dot-sourced too, so `iex` cannot be tested inside one.
- **Mocks win:** a Pester mock is an alias, so it beats a function a scriptblock defines; that is how `-SkipPrerequisites` and `-RemoveSettings` are tested through `& ([scriptblock]::Create(...))` (29 November 2026, Pester 6.2.0).
- **Both editions:** ASCII only (5.1 reads a file without a BOM as ANSI); 5.1 writes a JSON array from `Invoke-RestMethod` as one object, so the release list is unrolled through the pipeline; preferences are set inside the entry functions, so `iex` leaves the session's; never `exit`. `Install.Tests.ps1` runs `test\Scripts\fixtures\Install-Under51.ps1` under `powershell.exe`.
- **The PATH** is read raw and written as `ExpandString` (`Get-CaderUserPath`, `Set-CaderUserPath`), so `%USERPROFILE%` entries stay unexpanded; an entry matches expanded, without a trailing backslash, in any case.
- **Previews:** `-Prerelease` takes the highest version (`Compare-CaderReleaseVersion`, Semantic Versioning precedence like `ReleaseVersion`) among the non-draft releases of `releases?per_page=100`, never the first listed: GitHub's list is not in version order (13 December 2026).
- **The digest:** a download whose release gives no SHA-256, or another, changes nothing.
- **Optional tools:** `gh` and `az` (with its azure-devops extension) are asked about one by one after the prerequisites, No by default, never as dependencies: each serves one host, and winget has no optional dependency.
- **Profiles on a first install:** with no earlier copy in the folder and no fragment (`Get-CaderProfileExecutable`), `Add-CaderTerminalProfiles` asks once, Yes unless no, and runs the new copy's `cader setup-terminal --yes` (`Invoke-CaderSetupTerminal`, mocked like the remove); never on an update, so a removal or a chosen sound stays.
- **The swap:** the zip is expanded into `Cader.new`, `update-channel.txt` (`stable`, or `preview` after `-Prerelease`) is written there, the old folder is renamed to `Cader.old` (which fails cleanly while a file is in use) and the new one into place.
- **The uninstall** deletes only the files Cader writes in `%LOCALAPPDATA%\Cader`, named in `Remove-CaderSettings` (`SourceConventionsShould.RemoveEveryStateFileOnUninstall` holds it to `JsonFileStore`), never `local`, and first runs the installed copy's `cader setup-terminal --remove --yes` by its full path.

## How Cader tells (`InstallKinds`, `UpdateChannels`)

- **Local build:** the program folder is `%LOCALAPPDATA%\Cader\local` or the version's prerelease starts `local`; channel `Local`, never checks, and `U` says to rerun `tools\install-local.ps1` (`UpdateStatus.LocalBuild`).
- **Script:** `%LOCALAPPDATA%\Programs\Cader`; its channel from `update-channel.txt`, stable when missing or unreadable.
- **Winget:** inside `%LOCALAPPDATA%\Microsoft\WinGet\Packages` or `%ProgramFiles%\WinGet\Packages`, read through `ProgramFolder.Of`, which follows the link. **By hand:** anything else.

## Copies

- **Copies** are found by folder, in `install.ps1`'s `Get-CaderCopies` and `Application\InstalledCopies` alike (keep them in step): the script's, `Source191.Cader_*` under both WinGet `Packages` folders, `Cader\local`, and any other `cader.exe` on the PATH, winget's `Links` left out. A first install beside a winget copy stops; an update only warns, so `U` works. `-Uninstall` asks once about removing them all, winget's through winget and first; the profiles go with the last copy or the one they start.
- **Cader never suggests switching install method;** switching is by hand (`install.ps1 -Uninstall`, then `winget install`).
