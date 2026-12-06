# Proposal

## Why

Step 12 of `openspec\implementation-plan.md`: three rows where the 5 December 2026 review found the diagnostics wrong. All three were confirmed with a failing test:

- **A stray `<` in a name:** an async lambda's or async local function's state machine is named `<<Method>b__0_0>d`, so a failure raised from one was logged as `Type.<Method`.
- **Count lines banded by a neighbour:** a problem report paired one snapshot of the child program counts with the lines rendered from a second, so a run counted in between (the sessions refresh runs git while a report builds) shifted the pairs: a failure's line could be left out first as if it had exited 0, and the last line was lost.
- **An address over the limit:** when the lines a report never leaves out (a crash line of many frames) were too long on their own, `FitWithin` gave text whose page address was still over 7,500 characters, so the issue page failed to open with nothing saying why.

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **`CodeName`** names a nested generated name by the method it was written in.
- **The count lines** are rendered and banded from one snapshot.
- **A report still too long** once every droppable line is left out is cut, with a note, to fit.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `diagnostics`: names from async lambdas and local functions.
- `problem-reports`: count bands and the address limit.

## Out of scope

Every other row of the implementation plan.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Code:** `Application\Diagnostics\CodeName`, `DiagnosticLine`, `Application\Reporting\ProblemReports`, `ProblemReport`.
- **Release:** `Version` 0.27.0-preview.14 and a CHANGELOG line.
