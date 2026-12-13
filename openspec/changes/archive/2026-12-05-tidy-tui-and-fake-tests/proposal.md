# Proposal

## Why

Step 20 of `openspec\implementation-plan.md`: the review's pass over `Tui`, `Architecture`, `TestDoubles` and `PortTypes` found 13 weak tests (an expected colour computed by the function under test, a fill never checked, read-backs, dialog tests that checked height but not width, a hotkey test that could pass vacuously, architecture rules that pass on an empty selection) and untested cases that are not bugs, among them a fake reading lines unlike its port.

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **Colours pinned as literals;** dialogs checked for width; the hotkey test proved able to fail; read-backs deleted; each architecture rule's selection shown to find types.
- **The untested cases;** `FakeFolders.Lines` reads as `File.ReadLines` does.

No behaviour changes; `skip_specs: true`.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Tests:** `test\Source191.Cader.Core.Tests` (`Tui`, `Architecture`, `TestDoubles`, `PortTypes`) and `FakeFolders`. No version raise.
