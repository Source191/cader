# Proposal

## Why

Nothing notices two copies of Cader on one machine, such as winget's once its package is approved beside the script's. The PATH's order picks one, both share the settings, state and Windows Terminal profiles, an older copy drops settings it does not know when it saves, `U` can reopen the other copy (the Cader profile names whichever ran `cader setup-terminal`), and uninstalling the script copy takes the profiles from the one that stays. And there is no single way to remove Cader completely.

**Implement with:** Opus 5.5 at high effort: deletion and winget calls in a script run by users, and a shared Windows Terminal fragment.

## What Changes

- **A first install stops beside a winget copy:** the install script names it and the command that removes it, and changes nothing. Updating a script copy that already sits beside one carries on with a warning, so `U` keeps working.
- **Remove every copy:** when `-Uninstall` finds more than the script copy (a winget package, local builds), it lists them and asks once whether to remove them all, No unless the user says yes. `-Uninstall -Everything` removes every copy, the profiles, the settings and history and asks nothing. With no script copy, `-Uninstall` still offers the others.
- **winget's copy is removed by winget** (`winget uninstall --id Source191.Cader --exact --source winget`); a refusal is said with the command to run by hand, and the rest carries on.
- **What stays is told:** removing one copy of several keeps the settings and any profile that names a remaining copy. A copy found only on the PATH, extracted by hand, is named and never deleted.
- **Never touched:** Claude Code, its sessions, its settings (the terminal bell included) and the prerequisites.
- **The update reopens the same copy:** the Cader profile is used only when it starts this copy; otherwise the copy is started by its full path.
- **The Config tab says which copy this is:** a Cader row with how it was installed, its channel and folder, in amber when another copy is found.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `installation`: the install stops beside a winget copy; the uninstall finds every copy and removes them on request.
- `tool-updates`: the update tab reopens the copy that was updated.
- `config-tab`: the setup names the running copy and any other.

## Out of scope

- Moving settings or an install between methods; Cader never suggests switching.
- Making winget's own installer detect a script copy: a portable package runs no code.
- Finding copies extracted by hand anywhere but on the PATH.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `install.ps1` and its tests; `Application\InstalledCopies` (new), `SetupFactsReader`, `SetupFacts`, `ConfigRows`, `WordingOfConfig`; `ITerminalFragment` (whose executable its console profile starts), `TerminalFragment`, `WindowsTerminal.ConsoleTab`; the composition and `SceneHost`.
- `README.md`, the user guide, `installing.md`, `CHANGELOG.md` and `Version`.
