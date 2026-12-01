# Proposal

## Why

The release mutation run for 0.23.0-preview.7 (run 46502360406) failed under the strict release rule with three mutants that survived in the What's new dialog's wrapping (issue #429): two in `HangingWrap` and one in `NotesFit`. Every release run that reaches this code fails until they are killed, so a red run says nothing new.

## Benefit

- **Maintainers:** the release mutation run goes green again, so a red one means a real gap in a new change.
- **Behaviour:** rules the wrapping already has are held by facts: later lines hang no further in than half the box, a long word after a deep indent is cut on the first line rather than leaving it blank, and the dialog is as wide as its longest line, not its first or shortest.

## What Changes

- **`HangingWrapShould`:** a line indented past half the box hangs its later lines at half (line 21, `room * 2`); a line indented half the box plus one, with one long word, cuts the word at the width instead of breaking at the last leading space (line 46, `space >= indent`).
- **`NotesFitShould`:** the longest-line fact passes shorter lines either side of the long one (line 17, `lines.Min`).

Each new fact passes at once, since the code is already right; each is shown to fail with its mutant applied by hand, then reverted.

Out of scope:

- Any change under `src`: no mutant here is equivalent.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. No requirement changes; the change declares `skip_specs: true`.

## Impact

- **Implement with:** Claude Opus 5.5 (`claude-opus-5-5`) at low effort: three facts for mutants already located.
- **Tests:** `HangingWrapShould` and `NotesFitShould` (Core.Tests).
- **Version and changelog:** none; nothing under `src` changes.
