# Proposal

## Why

The What's new dialogue cuts every entry at the edge of the screen: 0.22.0's entries run to several hundred characters, so most of each cannot be read. It is as wide as the longest entry, up to the whole screen, and its text scrolls only after Tab, which nothing says.

**Implement with:** Opus 5.5 at medium effort: a small layout and one control, with Terminal.Gui's behaviour to see on a real screen.

## What Changes

- **Entries wrap,** their later lines under the text and not under the bullet, at most 100 columns wide and narrower on a smaller screen; a resize wraps them again.
- **It scrolls as it opens:** Up, Down, PageUp, PageDown, Home, End and the mouse wheel move the text, while Later or Close keeps the focus, so an Enter pressed as it opens still changes nothing.
- **A scroll bar** shows when there is more than fits.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `release-notes`: the whole of each entry can be read in the What's new dialogue.

## Out of scope

- The help, whose lines are short and which is focused as it opens.
- What the notes say.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `HangingWrap` and `NotesFit` in Core, `NotesBox` and `WhatsNewDialog` in the Tui, `terminal-gui-dialogs.md`, the user guide if it describes the dialogue, `Version` 0.23.0-preview.7 and `CHANGELOG.md`.
- The text can no longer be focused, so it cannot be selected with the keyboard.
