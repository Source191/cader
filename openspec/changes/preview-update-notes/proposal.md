## Why

Updating a preview-channel script install from 0.22.0-preview.72 to 0.22.0-preview.73 showed two faults. The `U` dialogue said "The notes for this release could not be read" although they were read: every preview's entries live under the changelog's Unreleased section, which Cader skips, so between two previews there is never anything to list, and an empty list reads as unreadable notes. Then the restarted Cader kept the update tab's "Update Cader" title and fixed colour, because it was started inside that tab, which was opened with a fixed title and colour that block Cader's own.

**Implement with:** Opus 5.5 at medium effort: the notes change is a pure domain rule with sociable tests, and the tab change is a script line built from an adapter's argument list, with the security rules for wt.exe arguments and PowerShell quoting to keep.

## What Changes

- Cader reads a changelog's Unreleased entries, with the same control-character cleaning and skipping of unknown lines as a version section, and records them with the newest release's notes (a recorded text reads back with them).
- When the newest offered release is a prerelease, the What's new dialogue before an update lists, newest first, a section headed with that version and "(preview)" holding its Unreleased entries that are not already in the running copy's own changelog (matched on kind and text), then any stable sections between the two versions as today; Internal entries stay hidden.
- "The notes could not be read" is said only when they could not be read. Notes that were read but name nothing in the range say there are no changes you would notice. When the running copy's own changelog cannot be read, every Unreleased entry of the newest is listed, after a line saying some may already be in this copy.
- After a successful update, the update tab (winget or script) opens Cader in a fresh Windows Terminal tab, in the Cader profile when `setup-terminal` has installed it, otherwise running `cader.exe` by its full path with no fixed title or colour, and closes itself. A failed update keeps the tab open with its hint, as now.
- The start-up What's new dialogue still shows nothing for a prerelease.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `release-notes`: the What's new dialogue before an update lists a prerelease's new Unreleased entries and tells unread notes apart from notes with nothing to show; the package requirement no longer says the Unreleased section is never shown.
- `tool-updates`: a successful update starts Cader in a fresh tab that sets its own title and colour, and closes the update tab.

## Out of scope

- The start-up What's new dialogue for prereleases (left showing nothing, as decided).
- Prerelease sections written as `## 0.22.0-preview.73` in the changelog; Cader's changelog keeps previews under Unreleased.
- Checking that the Cader profile's command line still names this copy's program.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `Domain\ReleaseNotes` (Unreleased entries, the prerelease section), a new `Domain\ReleaseChanges`, `ReleaseSection`'s doc.
- `Application\Views\SelfUpdate`, `UpdateDecision`, `Application\UpdateCheck` (reads the packaged changelog when a prerelease is offered), `Application\WordingOfReleaseNotes`, `Tui\DialogEffects`.
- `Ports\IWindowsTerminal` gains the call that opens Cader in a fresh tab, a new `Ports\WindowsTerminalCall`; `Adapters\Terminal\WindowsTerminal` and `WindowsTerminalArguments`; `Application\TabScripts` and `StartUpdateHandler`.
- Wiring in `ConsoleComposition` and `tools\ReadmeScene\SceneHost`; `FakeWindowsTerminal`, `FakePackagedReleaseNotes`.
- `.claude\rules\installing.md`, `docs\verified-facts\installing.md`, `CONTRIBUTING.md`'s changelog section; `CHANGELOG.md` and `Version` (0.22.0-preview.74).
- **Implement with:** Opus 5.5 at medium effort (reason above).
