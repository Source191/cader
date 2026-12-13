# Proposal

## Why

Step 19 of `openspec\implementation-plan.md`: the review's pass over `Application\Views` found 16 weak tests (read-backs of settings, constructors and `with` messages, marker interfaces the compiler guarantees, names their bodies did not check, a record compared with a copy of itself, three copies of one fit test) and about 20 untested cases that are not bugs.

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **Read-backs and marker checks deleted;** names fixed to match their bodies; the wizard fits one Theory; the focus test checks the repository confirmation it decides.
- **The untested cases**, as many as are cheap; the rest listed for the owner.

No behaviour changes; `skip_specs: true`.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Tests:** `test\Source191.Cader.Core.Tests\Application\Views`. No version raise.
