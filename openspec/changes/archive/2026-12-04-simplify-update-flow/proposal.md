# Proposal

## Why

Updating from 0.24.3 to 0.25.0 showed four problems. `U` asks GitHub again although the header already names the release, so the dialogue opens after an unknown wait. Because of that wait Later is its default, so Enter does nothing. The new version then shows the same notes a second time, as a modal before the console that keeps the sessions from loading until it is closed. Meanwhile the update tab shows only the profile's output while it waits and installs. Once that dialogue is closed, the notes cannot be read again anywhere in Cader.

**Implement with:** Opus 5.5 at medium effort: it mostly removes code and reuses the existing What's new dialogue. The convention and wording tests catch most slips, and the update tab and start-up paths are covered by the owner's smoke checks.

## What Changes

- **U opens at once:** when the update check already knows of a newer release, `U` opens the What's new dialogue straight away from what is recorded, with no request.
- **U shows what's new when there is nothing to update:** with no newer release known, `U` opens the running version's release notes at once, newest first, from the notes inside the installed copy, with Close alone. Any check it makes runs behind them and answers on the status line; a release found that way is announced there, never in a dialogue that opens later.
- **Update now is the default:** Enter chooses Update now; Esc chooses Later. **BREAKING** (behaviour): Enter as the dialogue opens used to do nothing.
- **Release page goes:** the dialogue's Release page button and the `OpenReleasePage` effect, handler and outcome are removed. A hand install's Update now opens the release page itself, which is where that install downloads from, and unread notes give the page's address as text.
- **Notes shown once:** choosing Update now records the newest stable version as the last one run, so the updated copy does not show the same notes again.
- **No modal before the console:** the first start of a newer version, updated outside Cader (for example `winget upgrade --all`), says on the status line that Cader was updated and to press `U` to see what's new, while the sessions load. The What's new dialogue never opens before the console.
- **A tab that says what it does:** the update tab clears the profile's output and says which versions it is updating between and that it is waiting for the console to close.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `release-notes`: the dialogue before an update defaults to Update now and has no Release page; the first start after an update uses the status line instead of a modal; `U` shows the running version's notes when there is nothing to update.
- `tool-updates`: `U` asks only when no update is known and answers on the status line; a hand install's Update now opens the release page; the update tab says what it is doing.

## Out of scope

- How often the update check asks, its sources and the channels.
- How the update tab updates each install kind, and how it reopens Cader.
- A tab, a Config row or an unread marker for the release notes.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Opus 5.5 at medium effort.
- **Removed:** `OpenReleasePage`, `OpenReleasePageHandler`, `OpenReleasePageOutcome` and their wording and tests; `UpdateDecision.Announce`, `IEffectContext.InFront`, `WhatsNewAtStart`, the `opening` parameter of `IConsoleScreen.Run` (and `ScriptedConsoleScreen`), the dialogue run before the console in `ConsoleScreen.Run`; `Wording.ReleasePageButton`.
- **Changed:** `SelfUpdate`, `DialogEffects.ConfirmUpdate`, `WhatsNewDialog` (`ShowAfterUpdate` becomes `ShowNotes`), `WhatsNewOnStart`, `ScreenLoop`, `UpdateCheck` (announcements move out; own notes come from the shared read), `StartUpdateHandler` (records the last run, opens the release page for a hand install), `TabScripts.Update` and `ScriptUpdate`, `ConsoleComposition`.
- **New:** `Announcements`, a `PackagedNotes` read once per run and shared, `ReleaseNotes.UpTo` and `OwnUnreleased`, and the status message for an update made outside Cader.
- **Docs and checks:** `updating.md`, `checks.md` and `docs\verified-facts\checks.md` (the two owner smokes), `terminal-gui-dialogs.md` (the first runnable dialogue fact no longer applies to Cader), the user guide, the README's line on `U`, `CHANGELOG.md` and the `Version` in `src\Source191.Cader\Source191.Cader.csproj`.
