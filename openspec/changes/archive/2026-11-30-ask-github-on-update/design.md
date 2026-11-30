# Design

## Context

`ScreenLoop` runs `UpdateCheck.RunAsync` once on a pool thread. `U` is `SelfUpdate`, a dialog effect that reads `UpdateCheck.Status` on the UI thread and either shows What's new or a message. Every request goes through `IPackageVersions`, which answers within three seconds or with nothing learned.

## Goals / Non-Goals

**Goals:** `U` never says there is nothing newer without having asked; an open console learns of a release within a day; no request Cader makes by itself is added. **Non-Goals:** polling for releases, or finding one sooner without a key.

## Decisions

- **One asker:** `UpdateCheck.AskAsync` makes the request, records it and replaces what is known, and answers a closed `UpdateAnswer`: `Known` (with how long ago the source was asked) or `Unreachable`. `RunAsync` makes the same look when `ShouldCheck` says so. Looks run one at a time, so the second reads what the first recorded and the timed check and `U` never ask twice at once. Joining a running look was rejected: a timed one that is not due asks nothing.
- **Five minutes** (`RefreshTimes.UpdateAskAgain`): at most 12 asks an hour, each up to two requests, inside GitHub's 60 unauthenticated requests an hour for an address, which other tools share. The record is read again first, so another console's check counts.
- **No new effect or handler:** `IEffectContext.RunInBackground` is for work whose outcome needs a question, as the problem report is. `RunningEffects` refuses a second press, the status line says `Asking GitHub for a newer release...`, and a fault is reported as any action's. What's new is then shown from `UpdateCheck.Status` as today.
- **When `U` makes no request** (off, opted out, local build) `SelfUpdate` refuses at once as today, with no effect.
- **An answer that arrives under another dialog** (`IEffectContext.InFront`: this tab is shown and the main window is `app.TopRunnableView`) opens no dialog over it: the status line says the release is available and to press U, as a timed check does. The same holds when the user has changed tab meanwhile.
- **`U` announces nothing twice:** a release it finds is recorded and shown, so `TakeAnnouncement` stays empty for it.
- **Every hour, not a 24-hour delay** (`RefreshTimes.UpdateDue`): a delay does not count the time a laptop sleeps, and a failed check would wait a day. Each tick asks `ShouldCheck` by the wall clock over the record, so it makes a request at most once in 24 hours unless one failed. The `PeriodicTimer` takes the `TimeProvider`, and `ScreenLoop` still never awaits it. The loop is a class of its own, `UpdateWatch`, which the screen's quitting ends.
- **A failed timed check** stays silent and is tried again at the next hour, where today it waits for the next start.

Rejected: lowering 24 hours to a few, which adds requests for everyone and still lets `U` be wrong; asking on every start, the same.

## Risks / Trade-offs

- [`U` takes up to about six seconds on a bad network: two requests of three seconds] -> the console stays usable and the status line says what it waits for.
- [A dialog opens a moment after the key] -> only while no other dialog is open and the tab is the same.
- [More requests] -> only from a key, and at most one ask in five minutes.

## Open Questions

None.
