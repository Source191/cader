# Proposal

## Why

`install.ps1 -Prerelease` installs the first release that is not a draft in GitHub's release list, on the assumption that GitHub lists the newest first. It does not: on 13 December 2026 the list began `v0.27.0-preview.9 ... v0.27.0-preview.3, v0.27.0-preview.15 ... v0.27.0-preview.10`, so the script installed 0.27.0-preview.9 when 0.27.0-preview.15 was out. `U` on the preview channel runs the same script with `-Prerelease`, so after offering preview.15 it would install preview.9 again. The in-app check already takes the highest version it reads, but it reads only the first 30 entries, which a long run of previews (0.22.0 had 75) can push the newest out of.

**Implement with:** Sonnet 5.5 at medium effort: one PowerShell selection with its Pester tests and a page size in one adapter; no threading or file system.

## What Changes

- **Highest version, not first listed:** with `-Prerelease` the install script compares the tags of the releases that are not drafts by semantic version precedence and installs the highest, whatever order GitHub lists them in. A tag that is not a version is skipped, as the in-app check skips it.
- **A full page:** the install script and the in-app check (`GitHubReleaseVersions` on the preview channel) both ask GitHub for 100 releases, its largest page, rather than 30, so the newest is on the page they read.
- **Pinned by tests:** the out-of-order list above becomes a Pester case for the script and a case for the in-app rule, so neither can come to rely on GitHub's order again.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `installation`: the preview install takes the highest version among the releases, not the newest listed.
- `tool-updates`: the preview channel's check finds the highest version even when GitHub lists an older preview first.

## Out of scope

- The stable channel: `releases/latest` is GitHub's own choice of the newest stable release and is not a list.
- Reading more than one page of releases, or installing a chosen version (`-Version`).
- Repairing a preview install already on the wrong version: the owner installs the release carrying this fix once by hand, after which `U` works.
- Winget installs, which never see prereleases.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Code:** `install.ps1` (`Get-CaderRelease` and a version comparison that runs on Windows PowerShell 5.1), `test\Scripts\Install.Tests.ps1`; `src\Source191.Cader.Infrastructure\Packages\GitHubReleaseVersions.cs` and `GitHubReleaseVersionsShould`; a case in `UpdateCheckRuleShould`.
- **Release:** `GitHubReleaseVersions` is in the packaged tool, so `Version` rises to the next preview (0.27.0-preview.17 once #476 has taken .16) with a Fixed line in `CHANGELOG.md`. That prerelease carries the fixed `install.ps1`; `releases/latest/download/install.ps1` serves it from the next stable release.
- **Docs:** `.claude\rules\updating.md` and `installing.md` name the page size where they mention it.
