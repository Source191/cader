---
paths:
  - "**/TerminalSettings*.cs"
  - "**/TerminalFragment*.cs"
  - "**/TerminalSetup*.cs"
  - "**/TerminalProfile*.cs"
  - "**/HiddenTerminalProfile*.cs"
  - "src/Source191.Cader.Core/Application/TerminalSetup/**"
---

# Windows Terminal's fragment and settings

The profiles Cader adds and its one guarded write of `settings.json`. The probes are in `docs\verified-facts\windows.md`.

## Windows Terminal's settings.json

- **Changed only by** `Adapters\Terminal\TerminalSettings`, through one guarded write, only after `cader setup-terminal` has shown the entries and the user agreed (or passed `--yes`). Its `state.json` is only ever read.
- **Only two edits:** add the entry of a Cader profile Terminal hides as deleted (`HiddenTerminalProfiles.Of`), or with `--remove` take out an entry that is exactly the four-property entry setup adds (`TerminalProfileRecords.Read.Added`); an entry with any other property is the user's and stays.
- **Refused files:** a symbolic link or other reparse point (replacing the file would replace the link) and a read-only file, each a `TerminalSettingsEdit` case; setup then gives the entries to change by hand.
- **Only the profile list's text changes:** every other byte (comments, a byte order mark) stays. It re-parses the new bytes with the same comment-tolerant reader and writes nothing unless the list is exactly the original elements plus the added ones (or minus the removed), and unless the file as read holds the list the text walker found (a file naming `profiles` twice does not).
- **The write:** it writes beside the file, reads the file again and writes nothing when its bytes changed (most likely Terminal saving; a save between that read and the replace is still lost, as Terminal does not lock the file), then puts the new file in place with `File.Replace`, keeping the original as `settings.json.<yyyy-MM-ddTHH-mm-ss>.cader.backup` (UTC), which setup names.

## The fragment and Terminal's settings

- **The fragment:** `cader setup-terminal` writes a [fragment](https://learn.microsoft.com/windows/terminal/json-fragment-extensions) at `%LOCALAPPDATA%\Microsoft\Windows Terminal\Fragments\Cader\cader.json` (UTF-8, no BOM) adding the "Cader" and "Cader session" profiles with `bellStyle`, `bellSound` and `icon`.
- **The icon** is `logo.ico`, shipped from `assets\icon` and copied into the fragment's folder so a tool update cannot break the path; `--remove` deletes it with the folder. Windows Terminal has no escape sequence for an icon.
- **Loading:** Terminal reads fragments at start-up (a restart is needed), and a fragment cannot change `profiles.defaults`. The profile names live once in `Ports\TerminalProfiles`. While the fragment exists, `WindowsTerminal` adds `--profile "Cader session"` to every `wt new-tab`. What `wt` does with an unloaded profile is unverified.
- **Profiles hidden as deleted** (issue #218, 4 November 2026, 1.25.2733.0): Terminal lists every generated profile it has loaded in `generatedProfiles` in `state.json`, and hides one as deleted whenever `settings.json` has no entry with its `guid`. For the Store package both files are in `%LOCALAPPDATA%\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState`.
- **The profile id:** a fragment profile's `guid` is a version 5 UUID of its name (UTF-16LE) under the version 5 UUID of the fragment's folder name under `{f65ddb7e-706b-4499-8a50-40313caf510a}` (`Domain\TerminalProfileId`, which reproduces the issue's observed ids).
- **The fix:** adding the four-property entry (`guid`, `"hidden": false`, `name`, `source`) by hand brought the profile back with no restart. `setup-terminal` adds it after asking (`TerminalSettings.AddProfileEntriesAsync`) and `--remove` takes out an entry that still has exactly those four properties.
- **Computed, not yet seen in a real `state.json`** (13 November 2026): Cader `{3d7a06d2-710f-51d9-90c9-dacae2c3ab46}`, Cader session `{cdf8708d-a821-5c97-95d0-fea560807dea}`; Windows PowerShell `{61c54bbd-c2c6-5271-96e7-009a87ff44bf}` is the hash of its name directly under `{2bde4a90-d05f-401c-9492-e40884ead1d8}`.
- **Replacing `settings.json`** (15 November 2026, `TerminalSettingsShould.KeepTheFilesCreationTimeAndAccessRules`): [`File.Replace`](https://learn.microsoft.com/dotnet/api/system.io.file.replace) keeps the original's creation time, access rules and hidden attribute; `File.Move(..., overwrite: true)` keeps none of them.
- `File.Replace` over a read-only file throws `UnauthorizedAccessException` and changes nothing. So `TerminalSettings` refuses a read-only file before reading it, writes with `File.Replace` and names the backup `settings.json.<yyyy-MM-ddTHH-mm-ss>.cader.backup` in UTC.
