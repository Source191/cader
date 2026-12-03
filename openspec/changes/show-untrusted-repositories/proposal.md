# Proposal

## Why

Claude Code refuses to start a session in a repository it does not trust yet, and Cader only finds out after the wizard has been filled in and Start pressed (`drop-opening-prompt` then says how to trust it, and the name and description are typed again). A mark in the wizard's list would say so before anything is typed.

**Implement with:** Opus 5.5 at high effort: it reads a file Claude Code owns and does not document, so the facts come first and the reader must fail safe.

This is the second of three changes: it follows `drop-opening-prompt` and comes before `trust-from-the-wizard`.

## What Changes

- **Verified facts first:** how Claude Code records trust in `~\.claude.json` (`projects.<path>.hasTrustDialogAccepted`): the key's spelling on a developer machine, whether a trusted parent folder covers the folders under it, whether a linked worktree is covered by its repository, and how large the file is and how it is written. Recorded in `claude-code.md` and `docs\verified-facts\claude-code.md` before any code.
- **Trust is read, never written:** as the wizard opens, Cader reads only the trust flags from `~\.claude.json`, off the UI thread; anything unreadable means no marks, never a refusal.
- **The wizard marks untrusted choices:** a repository or root folder with no trust record reads `Northwind.Orders (not trusted yet)`, and with one selected the hint line says how to trust it. The launch's own answer stays the authority.
- **Project context:** `openspec\config.yaml`'s "depend only on the documented CLI surface" gains this one read as a named exception.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-launch`: the wizard marks the repositories and folders Claude Code does not trust yet.

## Out of scope

- Opening a tab to trust a repository from the wizard (`trust-from-the-wizard`).
- Writing or changing any trust record.
- Marking rows on the Sessions or Worktrees tabs.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Opus 5.5 at high effort.
- New `Ports\IWorkspaceTrust` with an adapter reading `~\.claude.json`, a fake in `TestDoubles`, a `Domain` rule for the path match (case, separators, parents if the facts say so).
- `WizardState`, `WizardRow` or `Wording.WizardListRow`, `Wording.WizardHint`, `LaunchWizardDialog`, `ConsoleComposition` and the README scene's wiring.
- `claude-code.md`, `security.md` (what is read and that it is never logged), `docs\verified-facts\claude-code.md`, `openspec\config.yaml`, the user guide.
