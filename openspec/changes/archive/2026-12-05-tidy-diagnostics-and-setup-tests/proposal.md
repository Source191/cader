# Proposal

## Why

Step 17 of `openspec\implementation-plan.md`: the review's pass over Application's Diagnostics, Detail, Effects, Reporting and TerminalSetup found 11 weak tests (constants read back, copies, a `foreach` of cases, a name its body did not check, a swallowed failure whose record went unchecked) and 14 untested cases that are not bugs (its five possible bugs were fixed in steps 11 and 12).

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **Read-backs deleted:** a record's equality, the heartbeat's interval, the fragment's source and bell constants, and a thread test that proved nothing.
- **Copies folded into Theories;** a failed read's last prompt and a refused crash file's log line asserted.
- **The untested cases**, each a new fact.

No behaviour changes; `skip_specs: true`.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Tests:** `test\Source191.Cader.Core.Tests\Application` (Diagnostics, Detail, Effects, Reporting, TerminalSetup) and `FakeTerminalFragment`. No version raise.
