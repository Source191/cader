# Proposal

## Why

xunit runs a class's tests one after another, and `GitCliIntegrationShould` holds 37 that drive the real git. On a 16-core machine on 30 November 2026 it took 112 s, while every other class that may run beside another had finished by 47 s, so it alone decides when the Infrastructure tests end, locally and in `check`.

**Implement with:** Opus 5.5 at low effort: the tests move as they are.

## What Changes

- **Six classes in place of one,** by what they ask of git, over a shared base class with the throwaway repository and its helpers. No test body changes but for the base class's names.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None: tests only (`skip_specs`).

## Out of scope

- The collections that run alone, which look at every process on the machine or set environment variables.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `test\Source191.Cader.Infrastructure.Tests` and the two test names in `windows-processes.md`.
- A runner has fewer cores than a desk machine, so it gains less; the pull request records both.
