# Proposal

## Why

Step 14 of `openspec\implementation-plan.md`: the review's pass over the Application tests A to R found 10 weak tests (a fixed 250 ms wait proving a lookup had not started, names that no longer match their bodies, a version check that passes for any output, read-backs and copies) and 11 untested cases that are not bugs.

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **A signal in place of a fixed wait:** `FakePullRequests.MostAtOnce` shows the four-lookup limit held.
- **Names and bodies agree;** the version check pins a version line; read-backs and copies go.
- **The untested cases:** failed config and account writes, a failed first listing, a root's new folder, `setup-terminal --remove`, a non-numeric claim, relative PATH entries, the leftover limit's edges, sessions on partial rows.

No behaviour changes; `skip_specs: true`.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Tests:** `test\Source191.Cader.Core.Tests\Application` (A to R) and `FakePullRequests`. No version raise.
