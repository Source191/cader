# Proposal

## Why

Step 2 of `openspec\implementation-plan.md`: five places where the 5 December 2026 review found a state file written over or left without its content. The worst: a `config.json` Cader cannot read (a typo from a hand edit, a value of the wrong type) starts Cader with every default, as it should, but the next save, even a single toggle, then writes those defaults over the user's roots and editor. One account entry missing a member loses every remembered account. A read-only record file makes forgetting it throw, and a refused move leaves `settings.json.cader-tmp` beside Claude Code's settings.

**Implement with:** Opus 5.5 at high effort: file replacement, where a wrong fix loses data.

## What Changes

- **A save never writes over a config it could not read:** saving to a `config.json` that exists but cannot be read is refused, and the status line says the file could not be read and to fix or remove it. Reading such a file still gives every default, as now.
- **One bad account loses only itself:** each entry of `accounts.json` is read on its own, so an entry that leaves out a member, or is `null`, is skipped and the others kept.
- **A read-only record is forgotten:** forgetting a record whose file is read-only clears the attribute and deletes it, and a file that still cannot be deleted is left without an error.
- **No temporary file is left:** when the move over `settings.json` is refused, the temporary file is deleted before the failure is reported.
- **A replace that stops half-way:** `TerminalSettings` deletes its temporary file after `File.Replace` even if Windows stopped after renaming `settings.json` to the backup. No way was found to make Windows stop there (every failure tried leaves both files as they were), so this row is left unverified and the code unchanged.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `settings`: a save is refused, with a reason, when `config.json` exists but cannot be read.
- `session-accounts`: an `accounts.json` entry that cannot be read loses only itself.

## Out of scope

- Telling the user at start that `config.json` could not be read: the Config tab still shows the defaults until a save says why it was refused.
- A `File.Replace` that stops half-way, until the owner sees one.
- Every other row of the implementation plan.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Opus 5.5 at high effort.
- **Code:** `Infrastructure\State\JsonFileStore`, `Infrastructure\Claude\ClaudeSettings`, `Ports\IUserConfig` (its contract).
- **Tests:** `JsonFileStoreShould`, `ClaudeSettingsShould`, `InMemoryState` if its contract changes.
- **Release:** `Version` 0.27.0-preview.4 and a CHANGELOG line.
