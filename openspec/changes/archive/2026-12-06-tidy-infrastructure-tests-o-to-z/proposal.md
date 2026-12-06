# Proposal

## Why

Step 22, the last of `openspec\implementation-plan.md`: the review's pass over `Infrastructure.Tests` from `OneTypePerFileShould` on, with `Contract`, found 8 weak tests (a name promising "report nothing" over a check that nothing throws, three copies of one timing rule, a read-back of a record's default, a listing check on a non-nullable list, a template check satisfied by any required field, a constant read back in place of the client's own timeout, a commit time that accepted any time) and untested cases that are not bugs. With every step done, the plan file goes.

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **Names, Theories and exact values** for the weak tests; the listing check that proved nothing is deleted (the gated `Contract` tests cover the listing).
- **The untested cases**, as many as are cheap; the rest listed for the owner.
- **`openspec\implementation-plan.md` deleted;** its "Found later" list moves to the pull request.

No behaviour changes; `skip_specs: true`.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Tests:** `test\Source191.Cader.Infrastructure.Tests` (O to Z). No version raise.
