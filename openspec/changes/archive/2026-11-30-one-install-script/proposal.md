# Proposal

## Why

`install.ps1` and `uninstall.ps1` repeat nine functions, because each must stand alone under `irm | iex`, so a fix to one can miss the other. It has already happened to their data: the uninstall's list of state files lacks `claude-version.json`, so removing settings leaves that file and its folder behind. The install also accepts a download whose release gives no SHA-256, and its minimum Claude Code version is held in step with the program by nothing. Now is the moment to merge them: no stable release carries either script yet.

**Implement with:** Opus 5.5 at high effort: a script that edits the PATH and deletes folders, on two PowerShell editions, and the release workflow that ships it.

## What Changes

- **BREAKING (previews only): one script.** `install.ps1 -Uninstall [-RemoveSettings]` does what `uninstall.ps1` did, and `uninstall.ps1` goes. The uninstall one-liner becomes `& ([scriptblock]::Create((irm https://github.com/Source191/cader/releases/latest/download/install.ps1))) -Uninstall`. Uninstall switches cannot be mixed with install ones.
- **Every state file is removed:** the list gains `claude-version.json`, and a test holds it against the files `JsonFileStore` writes.
- **A download with no SHA-256 is refused,** as a wrong one is.
- **The minimum Claude Code version** in the script is held to `ClaudeCodeSupport.Minimum` by `DocumentedMinimumShould`.
- **Multi-line text:** messages of more than one line in the install script, the mutation report scripts and `claude-contract.yml` are written as interpolated here-strings instead of joined lines, with the same output.
- **No version defaults:** the three test helper parameters that default to a version become mandatory.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `installation`: one script installs and uninstalls; the zip and the release carry it alone; a download without a digest is refused; removing settings leaves no state file behind.

## Out of scope

- Detecting other installs and removing every copy (`two-installs`), and offering `gh` and `az` (`optional-pull-request-tools`).
- The pinned `wingetcreate` version in `publish.yml`, which is pinned with its hash on purpose.
- A `cader uninstall` command, an Apps and Features entry, and signing.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `install.ps1`; `uninstall.ps1` deleted; `test\Scripts\Install.Tests.ps1`, `Uninstall.Tests.ps1` and their fixtures; `Compress-WingetBuild.ps1` and its tests; `Source191.Cader.csproj` and its `README.md`; `pipeline.yml`'s release job; `DocumentedMinimumShould`; `Format-MutationComment.ps1`, `Compare-MutationReports.ps1`, `claude-contract.yml`.
- `README.md`, `docs\user-guide.md`, `MAINTAINING.md`, `.claude\rules\installing.md`, `CLAUDE.md`'s rule list; `CHANGELOG.md` and `Version`.
