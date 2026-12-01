# Proposal

## Why

The question dialogs hide what they ask about. `Confirm.Ask` sizes the dialog one row too short, so a one-line question (Delete branch after a removal, Quit) is drawn outside the dialog and only its title and buttons show, and every longer question loses its last line; the rename and description dialogs lose their hint the same way. Even in full, the branch questions do not say which repository the branch is in, and a `_` in a branch name is read as a hotkey mark and dropped.

Cader's Windows Terminal profiles and bells need a separate `cader setup-terminal` step that the README asks every new user to run, where most installers add their profiles as they install.

**Implement with:** Opus 5.5 at medium effort: a layout fix, wording and a small install script step.

## What Changes

- **Every question shows in full:** the question dialog and the name dialog leave room for every line, and no question label reads `_` as a hotkey mark.
- **Questions name what they act on:** both delete-branch questions name the repository and say what deleting loses; the typed confirmation names the repository (and branch) and what Esc keeps; the rename, description and account label prompts break onto a second line instead of running off the dialog.
- **The install script adds the profiles:** on a first install with no profiles yet, it asks once (Yes unless the answer is no) and runs the new copy's `cader setup-terminal --yes`; an update never runs it, so a removal or a chosen sound stays.
- **The README** describes how to use the profiles rather than the command, no longer mentions `cader here`, and says "slice" where it said "sliver", as `cader --help` does.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `console-layout`: every question shows in full and names what it acts on.
- `installation`: a first install offers the Windows Terminal profiles.
- `needs-input-notification`: the README describes using the profiles, and the user guide still names `cader setup-terminal`.
- `command-line`: the support line says "slice".

## Out of scope

- Naming which action is still running in the Quit question.
- Adding the profiles to an existing install on update, or to a winget install, which never runs the script.

## Impact

- `Confirm`, `NameDialog`, `TypedConfirmationDialog` and `DialogEffects` in the Tui; `Wording`, `WordingOfDescriptions` and `WordingOfAccounts`; `install.ps1` and its tests; the README, the user guide, `installing.md`; `Version` 0.24.0 and `CHANGELOG.md`.
