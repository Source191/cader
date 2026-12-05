# Proposal

## Why

Step 16 of `openspec\implementation-plan.md`: the review's pass over `Application\Actions` found 8 weak tests (a fixed 100 ms wait at a held folder, copies, a test in the wrong class, a wiring read-back, outcomes checked only by type) and 8 untested cases that are not bugs.

**Implement with:** Sonnet 5.5 at high effort.

## What Changes

- **`FakeFolders` counts deletion tries** and signals each, so the held-folder test waits on the first try, not on time.
- **Whole outcomes** in place of type checks; copies and the misplaced and wiring tests go.
- **The untested cases:** git refusing a removal, a leftover whose repository has gone, a refused update tab, a refused delete's description, a forgotten account, a resume that throws.

No behaviour changes; `skip_specs: true`.

## Impact

- **Implement with:** Sonnet 5.5 at high effort.
- **Tests:** `test\Source191.Cader.Core.Tests\Application\Actions` and `FakeFolders`. No version raise.
