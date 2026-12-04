# Design

## Context

See proposal.md - Why. Today:

- `DialogEffects.ConfirmUpdate` always runs `UpdateCheck.AskAsync` in the background and opens the dialogue from its completion. Because that can land on another tab or under another dialogue, `SelfUpdate.Decide` takes `IEffectContext.InFront` and falls back to `UpdateDecision.Announce`. Because it can land while the user is typing, `WhatsNewDialog` makes Later the default.
- `ScreenLoop` awaits `WhatsNewOnStart.DecideAsync` and hands the result to `IConsoleScreen.Run`, which runs the dialogue as the first runnable, before the frame and its timers exist.
- `UpdateCheck` holds the only announcement slot (`TakeAnnouncement`, drained by the screen on each redraw), and reads the running copy's notes lazily for previews. `WhatsNewOnStart` reads them again.
- The update tab's shell runs the user's profile (`-NoExit -EncodedCommand`) and prints nothing of its own before `Wait-Process`.

## Goals / Non-Goals

**Goals:**
- Every dialogue in the update flow opens in direct answer to a key, on the UI thread, never from a background completion.
- One read of the installed notes per run, shared by every reader.

**Non-Goals:**
- Changing the check's cadence, sources or record format; `update-check.json` and `last-run.json` keep their shapes.

## Decisions

- **U answers from the record when it can:** `ConfirmUpdate` reads `UpdateCheck.Status`. `Available` goes straight to the dialogue. Otherwise it starts the ask in the background when `SelfUpdate.Asks`, then opens the running version's notes (below), and the answer only ever becomes a status message: newly available is `StatusMessage.NewerReleaseFound`, and up to date, unreachable, off and local build keep today's messages. `SelfUpdate.Decide` splits into `Offer` (status and notes to `UpdateDecision.Ask`) and `Answer` (status and answer to a status message), and loses `inFront`, `UpdateDecision.Announce` and the `UnreachableException` arm. *Alternative:* keep asking on every `U` for freshness. Rejected: winget and `install.ps1` install the newest release whatever the dialogue named, and the status line after the start names the version actually installed.
- **Update now is the default:** with the dialogue only opened by the key, the stray-Enter hazard behind Later's default is gone. Update now becomes `IsDefault` and starts with the focus; it keeps no hotkey, so a second `U` does nothing; Esc stays Later. Terminal.Gui already starts the focus on the first button when the notes cannot take it (`terminal-gui.md`, 30 November 2026), so `Bind`'s explicit focus stays only to keep that independent of button order.
- **Release page folds into the hand install:** `StartUpdateHandler` takes `IDesktop` and, for `InstallKind.ByHand`, opens `ReleasePage.For(newest)` itself, answering `UpdateByHandOutcome.Opened` or `NotOpened(reason)`. `InstallKind.LocalBuild` never reaches it, as `SelfUpdate.Asks` refuses first; it keeps a no-tab outcome naming `tools\install-local.ps1`. `UpdateDecision.Ask` carries how the update happens (`UpdateRoute.InTab` or `ReleasePage`), so the dialogue's last line says either that Update now quits and updates in a new tab or that it opens the release page. Unread notes give the page's address as text, built by `ReleasePage.For`. This deletes `OpenReleasePage`, its handler, outcome, wording, status tones and tests.
- **The last run is recorded at Update now:** once `StartUpdateHandler` has opened the update tab for winget or a script install, and when the newest is stable, it writes it through `ILastRunVersion`. The new copy then starts with its own version recorded and says nothing. If the update fails, the old copy starts, finds a different version recorded, records its own and says nothing. If the installer brought a newer version than the one offered, `WhatsNewOnStart` names it. *Alternative:* a separate `notes-seen.json`. Rejected: another file and port for the same fact; the port's comment is reworded to "the newest version the user has been told about".
- **One announcement slot, shared:** the slot moves out of `UpdateCheck` into a small `Application\Announcements` (one `SharedSnapshot<StatusMessage>`, `Announce` and `Take`). `UpdateCheck` and the start-up decision both write to it, and `ScreenContext.TakeAnnouncement` reads it. *Alternative:* put the message in the initial `ConsoleState`. Rejected: it needs the decision before the screen runs, which is the wait this change removes.
- **The start-up decision runs beside the console:** `ScreenLoop` starts `WhatsNewOnStart` on a pool thread, as it starts `UpdateWatch`, and never awaits it before `screen.Run`. `DecideAsync` returns `StatusMessage.UpdatedTo(version)` (saying to press U to see what's new) or `None`, and the loop announces it. `WhatsNewAtStart`, the `opening` parameter and the pre-frame block in `ConsoleScreen.Run` go. The message is a `Hint`, so it stays until closed or replaced.
- **The installed notes are read once:** a `PackagedNotes` class (Application) reads `IPackagedReleaseNotes` once, on the start-up pool task, and keeps `PackagedNotesState` (`NotRead`, `Read(ReleaseNotes)`, `Unreadable`) in a `SharedSnapshot`. `WhatsNewOnStart` awaits that read; `UpdateCheck.OwnNotes` and `U` read the snapshot. This removes `UpdateCheck`'s own `IPackagedReleaseNotes` dependency and `OwnNotesForAsync`. An unreadable file is logged once, as `PackagedNotesUnreadable` is today.
- **Release notes from U:** with no update known, `ConfirmUpdate` opens `WhatsNewDialog.ShowNotes` (today's `ShowAfterUpdate`, Close alone, titled `WhatsNewAfterUpdateTitle(running)`) on the UI thread when the snapshot is `Read`; `NotRead` or `Unreadable` opens nothing, leaving the status line to the check's answer. The lines come from a new `ReleaseNotes.UpTo(running)` (every stable section at or below the running version, newest first), led on a prerelease by `ReleaseNotes.OwnUnreleased(running)` (Unreleased outside Internal, headed with the version and "(preview)"). No new key, effect or message: `U` is already on every tab's key bar and in the help. *Alternatives:* a Release notes tab, rejected because `ConsoleTab` is switched on in 23 places across six files and a table body draws rows, not wrapped prose; a Config row with an unread marker, rejected because it hides the notes behind a tooltip and needs a read state of its own.
- **The update tab speaks:** `TabScripts.Update` and `ScriptUpdate` take the running and newest versions. Each script now starts with `Clear-Host`, then `Write-Host` with `Wording.UpdateTabWaiting(current, newest)` passed through `PowerShellScript.Quote`, before `Wait-Process`. `StartUpdate` gains `Current` beside `Newest`, both taken from `UpdateDecision.Ask`.
- **Dead code goes in the same pull request:** `IEffectContext.InFront` and `TableBody.InFront` (no other caller), `UpdateCheck.Announce(ReleaseVersion)`, `Wording.ReleasePageButton`, `WhatsNewAtStart` and their tests.

## Risks / Trade-offs

- [Enter now updates] → the dialogue only opens on `U`, Update now has no hotkey, and Esc still backs out; a hand install's Enter only opens a page.
- [The record is a day old and names an older release than GitHub has] → the dialogue lists the older notes, the installer brings the newest, and the first start names the version installed.
- [The start-up message is missed among others] → it is a `Hint` that stays until closed or replaced, and `U` shows the notes whenever nothing newer is known.
- [The notes read late on a slow disc] → `U` answers on the status line alone until they are read; the start-up message waits for the read anyway.
- [A newer release is known when the user wants the running version's notes] → `U` offers the update, whose dialogue lists what is newer; the running version's notes are back on `U` once it is updated.
- [The owner's smokes change] → `smoke-whats-new` now checks the status line and the sessions view at once, and `smoke-update` checks Update now focused; both stay the owner's.

## Migration Plan

None: the state files keep their shapes. A copy updated from 0.25.0 or earlier with `U` still shows the status line message once, because the old copy did not record the last run at Update now.
