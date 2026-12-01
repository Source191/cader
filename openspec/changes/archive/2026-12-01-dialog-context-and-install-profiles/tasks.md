# Tasks

**Implement with:** Opus 5.5 at medium effort.

## 1. Questions in full

- [x] 1.1 `ConfirmShould`: every line of a one-, two- and four-line question lies inside the dialog above its buttons; a `_` is not a hotkey mark; the name dialog's hint lies inside it. Verify: red on the one row short dialog, then `Confirm.Compose` and `NameDialog.Compose`.
- [x] 1.2 `WordingShould`: the delete-branch questions name the repository and what deleting loses; the typed confirmation names the repository and branch and what Esc keeps; the rename, description and account prompts break onto a second line. Verify: `DialogEffects` and `TypedConfirmationDialog` use them.

## 2. Profiles at install

- [x] 2.1 `Install.Tests.ps1`: a first install asks once and runs setup, No or no one to answer names the command, an update or an existing fragment asks nothing, a failed setup still installs. Verify: red, then `Add-CaderTerminalProfiles`; the 5.1 harness passes.

## 3. Docs and release

- [x] 3.1 README: the profiles step without the command, no `cader here`, slice; the user guide's install and notifications sections; `installing.md`.
- [x] 3.2 `Version` 0.24.0 and its `CHANGELOG.md` section. Verify: `Assert-VersionBumped.ps1` and `Assert-ChangelogUpdated.ps1` against `origin/main`.

## Owner checks

- On a clean machine (or after `-Uninstall`), the one-liner asks about the profiles, and after a restart Windows Terminal lists Cader and Cader session.
- Remove a worktree with an unmerged branch: the Delete branch dialog names the branch and repository.
