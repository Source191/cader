# Proposal

## Why

Step 13 of `openspec\implementation-plan.md`: the Domain pass of the 5 December 2026 test quality review found 35 weak tests (22 of them reading back what a constructor or constant was given, which fail only when a value is changed on purpose) and 18 untested cases that are not bugs. Weak tests give false confidence and are copied by the next change.

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **Delete the read-backs:** 22 tests and the three files left empty or holding only those (`JobProcessShould`, `PullRequestLookupShould`, `SessionListingShould`, then `HeadShould` and `RefreshTimesShould`).
- **Assert the whole outcome** where a test checked only a type or one field.
- **Fold copied facts into Theories,** adding the missing rows the copies left out.
- **Cover the untested edges:** limits, rule order, network shares and parent segments, more text values in the contract.

No behaviour changes; `skip_specs: true`.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Tests:** `test\Source191.Cader.Core.Tests\Domain` only. No version raise.
