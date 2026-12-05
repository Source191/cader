# Proposal

## Why

Step 18 of `openspec\implementation-plan.md`: the review's pass over `Application\Launch` found 4 weak tests (a fixed wait proving a join had not finished, a reflection test named for behaviour it did not check, a name for a stage that no longer exists, four copies of one report test) and 10 untested cases that are not bugs.

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **The fixed wait goes;** the reflection test is deleted, the step test renamed and the four copies folded into one Theory.
- **The untested cases**, each a new fact or row.

No behaviour changes; `skip_specs: true`.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Tests:** `test\Source191.Cader.Core.Tests\Application\Launch`. No version raise.
