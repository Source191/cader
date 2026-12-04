# Tasks

**Implement with:** Opus 5.5 at medium effort: it mostly removes code and moves one dialogue behind a Config row. The convention and wording tests catch most slips, and the update tab and start-up paths are covered by the owner's smoke checks.

Code a task leaves with no caller is removed in that task, with its tests.

## 1. Release notes in the domain

- [ ] 1.1 `ReleaseNotesShould`: `UpTo(0.25.0)` lists every stable section at or below 0.25.0 newest first, and none above it. Verify: red, then `ReleaseNotes.UpTo`.
- [ ] 1.2 `ReleaseNotesShould`: `OwnUnreleased(0.26.0-preview.2)` is one section headed `0.26.0-preview.2 (preview)` holding the Unreleased entries outside Internal, and no section when there are none. Verify: red, then `ReleaseNotes.OwnUnreleased`.

## 2. Shared reads and announcements

- [ ] 2.1 `AnnouncementsShould`: `Take` answers what was last announced once, then `StatusMessage.None`. Verify: red, then `Application\Announcements`.
- [ ] 2.2 `PackagedNotesShould`: before the read the state is `NotRead`; one read of the `TestDoubles` fake gives `Read` or `Unreadable` (logged once as `PackagedNotesUnreadable`), and a second `LoadAsync` reads nothing more. Verify: red, then `Application\PackagedNotes`.
- [ ] 2.3 `UpdateCheckShould`: a newly found release is announced through `Announcements`, and a preview's `OwnNotes` comes from `PackagedNotes`; `UpdateCheck` no longer takes `IPackagedReleaseNotes`, and `Announce(ReleaseVersion)` and `TakeAnnouncement` go. Verify: red, then the change, and the existing announcement and own-notes tests still pass.
- [ ] 2.4 `WhatsNewOnStartShould`: the first start of a higher stable version answers `StatusMessage.UpdatedTo(version)`, and every case that showed nothing answers `None`, with the last run recorded as before; it reads the notes through `PackagedNotes`. `WhatsNewAtStart` goes. Verify: red, then the change.
- [ ] 2.5 `StatusTonesShould` and the wording tests: `UpdatedTo` and `ReleaseNotesNotRead` are `Hint`s, with words naming Config's Cader row and that this copy's notes could not be read. Verify: red, then `Wording`.

## 3. Deciding the update

- [ ] 3.1 `SelfUpdateShould`: `Offer` turns `Available` and its notes into `UpdateDecision.Ask` with its `UpdateRoute` (`InTab` for winget and script, `ReleasePage` for a hand install); `Answer` turns an asked status into a status message, with newly available as `NewerReleaseFound`. `inFront`, `UpdateDecision.Announce` and `Decide` go. Verify: red, then the change; every former `Decide` scenario is covered by one of the two.
- [ ] 3.2 `WordingOfReleaseNotesShould`: the dialogue's last line follows the route, and unread notes give `https://github.com/Source191/cader/releases/tag/v0.21.0` as text with no Release page; `ReleasePageButton` goes. Verify: red, then `WordingOfReleaseNotes`.

## 4. Handlers and the update tab

- [ ] 4.1 `TabScriptsShould`: both update scripts start with `Clear-Host` and a `Write-Host` of `Wording.UpdateTabWaiting(0.24.3, 0.25.0)` as a quoted value, before `Wait-Process`. Verify: red, then `TabScripts.Update` and `ScriptUpdate` taking both versions.
- [ ] 4.2 `StartUpdateHandlerShould`: `StartUpdate` carries `Current` and `Newest`; for a winget or script install the handler writes a stable `Newest` as the last run once the tab opened, and writes nothing for a prerelease or when the tab did not open. Verify: red, then the handler with `ILastRunVersion`.
- [ ] 4.3 `StartUpdateHandlerShould`: a hand install opens `ReleasePage.For(newest)` through the `TestDoubles` desktop and answers `UpdateByHandOutcome.Opened`, or `NotOpened` with the reason; a local build opens nothing and names `tools\install-local.ps1`. `OpenReleasePage`, `OpenReleasePageHandler`, `OpenReleasePageOutcome`, their registration, wording, tones and `OpenReleasePageHandlerShould` go. Verify: red, then the change, and `WordingOfOutcomesShould` and `StatusTonesShould` pass.

## 5. The Config tab

- [ ] 5.1 `ConfigViewShould`: Enter on the Cader setup row acts with `ShowReleaseNotes`; Enter on every other setup row still explains. Verify: red, then `ShowReleaseNotes` and `ConfigView.Enter`.
- [ ] 5.2 `WordingOfConfigShould` and `ConfigRowsShould`: the Cader row's value starts with the running version and its tooltip says Enter shows the release notes. Verify: red, then the wording.

## 6. Screens and the start

- [ ] 6.1 `WhatsNewDialogShould`: before an update the buttons are Update now and Later, Update now is the default and starts focused, Enter after PageDown updates, Esc does not; `ShowNotes` has Close alone. `ShowAfterUpdate` becomes `ShowNotes`. Verify: red, then `WhatsNewDialog`.
- [ ] 6.2 `DialogEffectsShould`: with an update known `U` opens the dialogue at once and makes no request; with none known it asks and a found release reaches the status line, never a dialogue; `ShowReleaseNotes` opens `ShowNotes` from a `Read` snapshot and says `ReleaseNotesNotRead` otherwise. `IEffectContext.InFront` and `TableBody.InFront` go. Verify: red, then `DialogEffects`.
- [ ] 6.3 `ScreenLoopShould`: the screen runs without waiting for the start-up decision, whose message is announced; `IConsoleScreen.Run` takes only the state, and `ScriptedConsoleScreen` with it; the dialogue block before the frame in `ConsoleScreen.Run` goes. Verify: red, then `ScreenLoop`, and `dotnet build -c Debug` passes.
- [ ] 6.4 `ConsoleComposition`, `Composition` and the README scene's wiring: one `Announcements` and one `PackagedNotes` shared, the desktop and last-run port given to `StartUpdateHandler`. Verify: `dotnet test -c Debug --no-build` and `dotnet format --verify-no-changes` pass.

## 7. Docs, checks and release

- [ ] 7.1 `tools\HeadlessTerminal`: `smoke-update` expects Update now focused and Esc to close; `smoke-whats-new` expects the sessions view at once with the updated message on the status line. Verify: the tool builds and `CONTRIBUTING.md`'s smoke check passes on a CI build.
- [ ] 7.2 Rules and facts: `updating.md` (U from the record, the hand install's page, the last run at Update now, the tab's words), `checks.md` and `docs\verified-facts\checks.md` (the two smokes), `terminal-gui-dialogs.md` (the first-runnable dialogue no longer used by Cader). Verify: `Assert-ClaudeContextBudget.ps1` passes.
- [ ] 7.3 The user guide (Upgrading, the Config tab's Cader row, the privacy line on `U`'s request) and the README's line on `U`. Verify: the README image and link checks pass.
- [ ] 7.4 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` and add the Changed and Removed `CHANGELOG.md` entries ending with the pull request's number. Verify: the changelog check passes.
- [ ] 7.5 Owner checks: `smoke-update` and `smoke-whats-new` on a stable build with seeded state, and one real update with `U` that ends with no repeated notes. Verify: the owner ticks them in the pull request.

## Workflow follow-up

- Archive the change in the pull request that completes it.
