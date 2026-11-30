# Proposal

## Why

Cader asks for a newer release only as the console starts, and only when it last asked at least 24 hours ago. `U` never asks. On 30 November 2026 a console on 0.22.0-preview.73 was started at 16:25, three minutes after 0.22.0 was published and 20 hours after the last check; `U` answered "This is the newest release.", which was not true, and nothing on the screen said how old that answer was. A console left open for days never asks again.

**Implement with:** Opus 5.5 at medium effort: the reducer and the words are small, but the answer arrives while the screen is in use.

## What Changes

- **`U` asks first.** It asks the source the install follows, unless it was asked in the last five minutes, then opens What's new or says there is nothing newer. While it asks, the status line says so and the console stays usable.
- **The answer says when it is from:** `0.22.0 is the newest release (checked just now).` in place of `This is the newest release.`
- **A request that fails is said,** because the user asked: the status line says GitHub could not be asked. When a newer release is already recorded it is offered all the same.
- **A console left open asks too:** once an hour it looks whether 24 hours have passed since the recorded check, so it asks at most once a day by itself as before, and a day that started offline is caught up within the hour.
- **Off stays off:** with Check for updates off, `CADER_NO_UPDATE_CHECK` set or a local build, `U` makes no request and answers as today.
- **The words that promise "at most once a day"** (the Config tab, the user guide, the README's privacy line) say that `U` asks as well.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `tool-updates`: `U` asks for the newest release; an open console checks daily; the answer says its age and a failed request is said.

## Out of scope

- The 24 hours between Cader's own checks, and a setting for it.
- Showing U on the key bar when no newer release is known.
- Which release is offered: still the highest the copy's channel follows.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `UpdateCheck`, `UpdateCheckRule`, `RefreshTimes`, `ScreenLoop`, `SelfUpdate` and its decision, `DialogEffects` and `IEffectContext`, a new `UpdateWatch`, the `Wording` files with their facts, `ConsoleComposition`, `SceneHost`; README, user guide, `updating.md`; `CHANGELOG.md` and `Version`.
