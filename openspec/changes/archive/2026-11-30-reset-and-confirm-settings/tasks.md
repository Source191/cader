# Tasks

**Implement with:** Opus 5.5 at high effort. Step 6 of `openspec\implementation-plan.md`; compact only where it says. Each task is red, green, refactor, with a commit per step. Never the real `config.json`.

## 1. The settings file

- [x] 1.1 `SettingsFileShould`: each constant default is left out and every other value written; what is written reads back equal, for every setting at and off its default. Verify: the test.
- [x] 1.2 `JsonFileStoreShould`: a left-out member is not in the file as null; a file from 0.22.0 naming all ten still reads. Verify: the test.
- [x] 1.3 `SettingsResetShould`: the defaults as a whole, and one setting of them, from any settings. Verify: the test.

## 2. The reducers

- [x] 2.1 `RefreshChangeShould`: each pair of intervals gives its case; equal intervals give none. Verify: the test.
- [x] 2.2 `SettingsViewShould`: Save asks when the interval changed, closes unchanged when not, saves on Confirmed and keeps the typed text on Keep editing; an invalid interval is refused before any question. Verify: the test.
- [x] 2.3 `ConfigViewShould`: `r` on each setting row, on a setting already at its default, on a root, a heading, a setup and an account row; `R` with and without anything to reset. Verify: the test and `KeyHelpParityShould`.

## 3. Handlers and words

- [x] 3.1 `ResetSettingsHandlerShould` (one handler over a `ResetTarget`) over `InMemoryState`, a toggle still being saved included. Verify: the tests, `EffectDispatcherShould`.
- [x] 3.2 `WordingOfResetShould` and `WordingOfConfigShould`: the change sentences for both tabs and all four cases, the reset questions, the tooltip with off told truly; tones in `StatusTonesShould`. Verify: the tests.

## 4. The dialogs

- [x] 4.1 `SettingsDialog` asks and stays open on Keep editing; `DialogEffects` flows for both resets; `DialogName` words. Verify: `DialogEffectsShould`; the dialogs themselves are the owner's check, because a saving key reaches the real `config.json` from the headless terminal.
- [x] 4.2 Key bar, help, user guide (reset from the tab and by hand), `console-refreshing.md`; `Version` and the CHANGELOG line. Verify: `WordingOfKeyBarShould` at 120 columns and every check in the plan's Rules.

## Owner checks

- `r` on Sessions refresh with an old saved 5, and Save with 1 in its dialog.

## Workflow follow-up

- Archive the change in its pull request and tick step 6.
