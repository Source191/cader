---
paths:
  - "**/UpdateChannel*.cs"
  - "**/UpdateSource*.cs"
  - "**/UpdateCheck*.cs"
  - "**/UpdateWatch*.cs"
  - "**/UpdateAnswer*.cs"
  - "**/StartUpdateHandler*.cs"
  - "**/GitHubReleaseVersions*.cs"
  - "**/ReleaseChangelog*.cs"
  - "**/TabScripts*.cs"
  - "**/SelfUpdate*.cs"
---

# Updating

What the update check and `U` do for each install kind (`installing.md`).

## The update check and `U`

- **The source** (`UpdateSources`): a winget install asks winget-pkgs (`WingetPackageVersions`), every other kind GitHub (`GitHubReleaseVersions`: `releases/latest` on the stable channel, `releases?per_page=100` on the preview one). Both use `GitHubClient` and read the notes through `ReleaseChangelog`.
- **The check:** `UpdateWatch`, started by `ScreenLoop` on a pool thread and never awaited (a fault is only logged), runs `UpdateCheck.RunAsync` as the console opens and every hour after, which asks at most once a day; `UpdateCheckRule` takes the channel, so only the preview channel checks a prerelease or offers one.
- **`U` with a release recorded** offers it at once and asks nothing (`SelfUpdate.Offer`): What's new with Update now the default and focused, its last line by `UpdateRoute` (a tab, or the release page).
- **`U` with none:** `DialogEffects` runs `UpdateCheck.AskAsync` in the background unless `SelfUpdate.Asks` says no (off, a local build), asking unless the record is under five minutes old, one look at a time with the timed check; `SelfUpdate.Answer` goes to the status line, a found release too, while the running version's notes (`PackagedNotes.Shown`, `Wording.WhatsNewIn`) open at once.
- **A running `cader.exe` locks its own files** (`winget.md`), so `U` updates from a tab of its own and Cader quits once it is open. Both scripts first clear the profile's output and say `Wording.UpdateTabWaiting`. Winget: `TabScripts.Update` (`Wait-Process` on this Cader, `winget upgrade --id Source191.Cader --exact --source winget` by winget's full path, a fresh Cader tab only on exit 0); no winget is `WingetMissingOutcome`.
- **Script:** `TabScripts.ScriptUpdate`: `Wait-Process`, the installed `install.ps1` copied to a temporary file (the install swaps the folder it sits in) and run by pwsh's full path with `-NoProfile -ExecutionPolicy Bypass -File <copy> -SkipPrerequisites`, and `-Prerelease` on the preview channel, a fresh Cader tab only on exit 0. No pwsh or no `install.ps1` as the key is pressed opens the release page, as a hand install does (`UpdateByHandOutcome`); a local build opens nothing.
- **The fresh tab:** the update tab's own `--title`, `--tabColor` and `--suppressApplicationTitle` would block Cader's title and colour, so on success it runs `IWindowsTerminal.ConsoleTab` (wt by full path: the Cader profile while it starts this copy, `ITerminalFragment.ConsoleProgram` and `ProgramFolder.AreOneProgram`, else `cader.exe`, neither with a title or colour) and `exit`s. wt.exe is a GUI-subsystem program (PE subsystem 2, 30 November 2026, Windows Terminal 1.25.3131.0), so PowerShell neither waits for it nor sets `$LASTEXITCODE`: there is no fallback.
- **Notes before an update:** a prerelease's are its changelog's Unreleased entries that the running copy's own changelog (`UpdateCheck.OwnNotes`, read once a prerelease is offered) lacks, matched on heading and text (`ReleaseNotes.PreviewSection`, `SelfUpdate.Offer`).
- **The last run:** once an update tab opens, `StartUpdateHandler` records a stable newest as the last run, so its first start says nothing. An update made outside Cader is said by `WhatsNewOnStart` (`StatusMessage.UpdatedTo`, a Hint) through `Announcements` once the console is open; nothing opens before it.
