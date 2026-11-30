# Proposal

## Why

F5 refreshes the shown tab on all three tabs, but only the help lists it, so a person looking at the key bar cannot tell it exists. It was left off when it was added; there is room: the widest second row, on Sessions, goes from 102 to 114 of 120 columns.

**Implement with:** Sonnet 5.5 at medium effort: keys are data and the facts say what to change.

## What Changes

- **F5 Refresh** joins the key bar's second row on every tab, before / Filter, clickable with its tooltip.
- **On a narrow terminal** it is dropped like any other item; ? Help and q Quit stay.
- **README images** show it, remade once in the step above, which changes them again.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `console-layout`: the key bar has F5.
- `config-tab`: its second row has F5.

## Out of scope

- What F5 does, or a message when it is pressed while a refresh runs (the ↻ beside the counts shows one is).
- Left, Right, < and >, which stay in the help alone.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `WordingOfScreens`, `WordingOfConsole` and their facts; the smoke script's key bar text; `assets\readme`; the user guide; `effects-and-views.md`; `CHANGELOG.md` and `Version`.
