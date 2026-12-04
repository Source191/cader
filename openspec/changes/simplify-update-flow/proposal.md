# Proposal

## Why

Updating from 0.24.3 to 0.25.0 showed four problems. `U` asks GitHub again although the header already names the release, so the dialogue opens after an unknown wait. Because of that wait Later is its default, so Enter does nothing. The new version then shows the same notes a second time, as a modal before the console that keeps the sessions from loading until it is closed. Meanwhile the update tab shows only the profile's output while it waits and installs. Once that dialogue is closed, the notes cannot be read again anywhere in Cader.

**Implement with:** Opus 5.5 at medium effort: it mostly removes code and moves one dialogue behind a Config row. The convention and wording tests catch most slips, and the update tab and start-up paths are covered by the owner's smoke checks.

## What Changes

- **U opens at once:** when the update check already knows of a newer release, `U` opens the What's new dialogue straight away from what is recorded, with no request. Only when none is known does it ask, and a release found that way is put on the status line, never in a dialogue that opens later.
- **Update now is the default:** Enter chooses Update now; Esc chooses Later. **BREAKING** (behaviour): Enter as the dialogue opens used to do nothing.
- **Release page goes:** the dialogue's Release page button and the `OpenReleasePage` effect, handler and outcome are removed. A hand install's Update now opens the release page itself, which is where that install downloads from, and unread notes give the page's address as text.
- **Notes shown once:** choosing Update now records the newest stable version as the last one run, so the updated copy does not show the same notes again.
- **No modal before the console:** the first start of a newer version, updated outside Cader (for example `winget upgrade --all`), says on the status line that Cader was updated and where to read what changed, while the sessions load. The What's new dialogue never opens before the console.
- **Release notes on the Config tab:** the Cader setup row names the running version, and Enter on it opens the release notes inside the installed copy, newest first, with Close.
- **A tab that says what it does:** the update tab clears the profile's output and says which versions it is updating between and that it is waiting for the console to close.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `release-notes`: the dialogue before an update defaults to Update now and has no Release page; the first start after an update uses the status line instead of a modal; the installed notes can be read from the Config tab.
- `tool-updates`: `U` asks only when no update is known; a hand install's Update now opens the release page; the update tab says what it is doing.
- `config-tab`: the Cader setup row names the version and Enter on it shows the release notes.

## Out of scope

- How often the update check asks, its sources and the channels.
- How the update tab updates each install kind, and how it reopens Cader.
- A key outside the Config tab for the release notes.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Opus 5.5 at medium effort.
- **Removed:** `OpenReleasePage`, `OpenReleasePageHandler`, `OpenReleasePageOutcome` and their wording and tests; `UpdateDecision.Announce`, `IEffectContext.InFront`, `WhatsNewAtStart`, the `opening` parameter of `IConsoleScreen.Run` (and `ScriptedConsoleScreen`), `WhatsNewDialog.ShowAfterUpdate` and the dialogue run before the console in `ConsoleScreen.Run`; `Wording.ReleasePageButton`.
- **Changed:** `SelfUpdate`, `DialogEffects.ConfirmUpdate`, `WhatsNewDialog`, `WhatsNewOnStart`, `ScreenLoop`, `UpdateCheck` (announcements take any status message; own notes come from the shared read), `StartUpdateHandler` (records the last run, opens the release page for a hand install), `TabScripts.Update` and `ScriptUpdate`, `ConfigView`, the Cader setup row's wording, `ConsoleComposition`.
- **New:** a `ShowReleaseNotes` view effect, a `PackagedNotes` read once per run and shared, and the status messages for an update made outside Cader and for notes not read.
- **Docs and checks:** `updating.md`, `checks.md` and `docs\verified-facts\checks.md` (the two owner smokes), `terminal-gui-dialogs.md` (the first runnable dialogue fact no longer applies to Cader), the user guide, the README's line on `U`, `CHANGELOG.md` and the `Version` in `src\Source191.Cader\Source191.Cader.csproj`.
