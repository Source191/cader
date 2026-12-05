# Proposal

## Why

Step 10 of `openspec\implementation-plan.md`: six rows where the 5 December 2026 review found a dialog or row showing less than it should. All six were confirmed with a failing test:

- **The wrong default button:** `Confirm` marked its first button the default, but Terminal.Gui's `AddButton` makes the last one added the default, so Enter pressed Keep or Cancel rather than the action the question offers, against what the dialog's own comment says.
- **A long question cut:** `Confirm` widened to at most 110 columns and never wrapped, so a line over 104 characters (a long branch in a long repository's name) was cut at the edge.
- **A long name cut:** the rename prompt had two fixed rows in a 72-column dialog, and the force warning three in a 94-column one, so a long session, repository or branch name was cut.
- **A line break in a status row:** git's and claude's own words can carry a line break, which stayed inside one status row.
- **A selection pushed off screen:** when rows arrived above the selected one, the table kept its scroll position and the selection slid below the bottom.

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **The first button is the default** in every question.
- **The three dialogs wrap their text** between words (a word wider than the dialog is broken) and grow a row for each extra line.
- **A line break in a status message starts a new row.**
- **The table follows the selected row** when rows arrive or go above it.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `console-layout`: the dialogs show the whole question with the first button the default; a status message breaks at a line break; the selection stays on screen.

## Out of scope

Every other row of the implementation plan.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Code:** `Tui\Confirm`, `Tui\NameDialog`, `Tui\TypedConfirmationDialog`, `Tui\TableScroll`, `Application\Views\StatusLayout`.
- **Release:** `Version` 0.27.0-preview.12 and a CHANGELOG line.
