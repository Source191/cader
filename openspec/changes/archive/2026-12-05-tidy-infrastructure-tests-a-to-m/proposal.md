# Proposal

## Why

Step 21 of `openspec\implementation-plan.md`: the review's pass over `Infrastructure.Tests` from `AzureDevOpsPullRequestsShould` to `MachineWidePingsDefinition` found 17 weak tests (copies, substring checks that most wrong answers hold, read-backs of the framework, a lookup over one folder named "any folder", a deletion inferred from an answer git also gives on failure) and untested cases that are not bugs.

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **Copies folded into Theories;** exact words pinned; read-backs deleted; names fixed or split.
- **The untested cases**, as many as are cheap; the rest listed for the owner.

No behaviour changes; `skip_specs: true`.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Tests:** `test\Source191.Cader.Infrastructure.Tests` (A to M). No version raise.
