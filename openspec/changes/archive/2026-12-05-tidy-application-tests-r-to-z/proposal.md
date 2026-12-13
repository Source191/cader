# Proposal

## Why

Step 15 of `openspec\implementation-plan.md`: the review's pass over the Application tests R to Z found 15 weak tests (three fixed-time waits, `GitCli` on the real clock in many classes, names that overclaim, read-backs and copies) and 22 untested cases that are not bugs.

**Implement with:** Sonnet 5.5 at high effort.

## What Changes

- **Signals in place of fixed waits** in `UpdateWatchShould`, `WorktreeInspectorShould` and `WorktreeInventoryRepositoriesShould`.
- **The fake clock for every `GitCli`** in the in-memory suite.
- **Names and bodies agree;** read-backs and copies go; the dialog titles are checked for every dialog, not counted.
- **The untested cases** this pass listed, with `InMemoryState`, `FakeFolders` and `FakePackageVersions` acting as their ports do where a case needed it.

No behaviour changes; `skip_specs: true`.

## Impact

- **Implement with:** Sonnet 5.5 at high effort.
- **Tests:** `test\Source191.Cader.Core.Tests` and three fakes. No version raise.
