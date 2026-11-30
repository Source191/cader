# Tasks

**Implement with:** Opus 5.5 at medium effort.

## 1. The lines

- [x] 1.1 `HangingWrapShould`: a short line is itself; a long one breaks between words with no word lost and no line over the width; a bullet's later lines start under its text; a word longer than the width is cut; a very narrow width still ends. Verify: red, then `HangingWrap`.
- [x] 1.2 `NotesFitShould`: 100 columns at most, the screen less two below that, 50 at least when the screen allows; the height counts wrapped lines up to nine tenths of the screen; a tiny screen does not throw. Verify: red, then `NotesFit`.

## 2. The dialogue

- [x] 2.1 `NotesBoxShould` over a real `TextView`: each scroll key moves the top row and stays in range, another key is left alone, showing other lines keeps the top row in range. Verify: red, then `NotesBox`.
- [x] 2.2 `WhatsNewDialog` uses both, fits again when the screen changes and forwards the keys. Verify: a throwaway program in the headless terminal at 120 by 36, 190 by 48 and 60 by 24, its observations in `terminal-gui-dialogs.md` and the evidence.

## 3. The release

- [x] 3.1 `Version` 0.23.0-preview.7 and a Fixed line in `CHANGELOG.md`. Verify: `Assert-VersionBumped.ps1` and `Assert-ChangelogUpdated.ps1` against `origin/main`.

## Owner checks

- What's new before the update to 0.23.0-preview.7 is still the old dialogue, drawn by the copy that is running; the new one shows from the update after it.
- Resize the window with it open: seen only through `IApplication.Screen`, as the headless terminal cannot be resized.

## Workflow follow-up

- Archive the change in its pull request.
