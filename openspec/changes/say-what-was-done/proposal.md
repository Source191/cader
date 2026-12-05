# Proposal

## Why

Step 7 of `openspec\implementation-plan.md`: five places where the 5 December 2026 review found work done and then a last step's failure reported as the whole. All five were confirmed with a failing test:

- **A start whose tab is refused:** the session was running, but the status line said the start failed, so a retry started a second session.
- **A rename whose reopened tab is refused:** the session was renamed, but the rename read as failed.
- **A refused tab's registration** stayed pending for its whole grace, so Enter on the row looked for a tab that never opened and said it could not be found, for 60 seconds.
- **An update record that cannot be written** hid the release the check had just found.
- **A resume that fails with no output** gave a blank reason ("Could not rename fix-123: ; ...").

**Implement with:** Opus 5.5 at medium effort.

## What Changes

- **A refused tab after a start or rename** says the session started or was renamed, and that Enter opens its tab.
- **A refused tab leaves no registration,** so Enter opens a tab at once.
- **A release found is offered** whether or not its record could be written; the next check asks again.
- **A silent resume failure** names claude's exit code.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-launch`: a started session whose tab is refused is reported as started.
- `session-attach`: a refused tab leaves nothing pending, and a renamed session whose tab is refused is reported as renamed.
- `tool-updates`: a release found is offered when its record cannot be written.

## Out of scope

Every other row of the implementation plan.

## Impact

- **Implement with:** Opus 5.5 at medium effort.
- **Code:** `Application\Actions\StartSessionHandler`, `RenameSessionHandler`, `OpenTabHandler`, the two outcomes and their words; `Application\UpdateCheck`; `Infrastructure\Claude\ClaudeCli`.
- **Release:** `Version` 0.27.0-preview.9 and a CHANGELOG line.
