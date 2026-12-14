# Proposal

## Why

Reading the code behind the owner's diagnostic log of 13 December 2026 turned up small things that mislead the next reader, with no behaviour change needed:

- **Doubled doc comments:** three members carry two `<summary>` blocks, the first left behind when the member it described moved: `PullRequestCatalogue.BranchAnswer` (line 269), `Wording.IsToday` (line 111, under a stray "problem report dialog's buttons" summary) and `Wording.WizardListRows` (line 396, under a stray "row of the wizard's list" summary). The compiler keeps the first, so the tooltip and the generated docs describe the wrong thing.
- **A leftover state folder:** `%LOCALAPPDATA%\Cader\launch-drafts` (last written 4 December 2026) outlived the drafts removed with the prompt in #440; nothing in `src` reads or writes it.

The stale "5-second Sessions cadence" comments in `RefreshCounts` are rewritten by `clearer-diagnostic-log`, which changes the value they argue for, so they are not repeated here.

## What Changes

- **Remove the three stray summaries,** keeping each member's own.
- **Add a convention fact** that fails for a member with more than one `<summary>`, so the next one is caught in the build's tests.
- **The leftover folder is removed by hand,** as a one-off step in the pull request: Cader deletes folders only through `IFolderDeleter`, which only `WorktreeRemover` holds, so it will not delete its own old state folder.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None: no behaviour changes (`skip_specs: true`).

## Impact

- **Implement with:** Sonnet at medium effort; three comment deletions and one source convention test.
- **Code:** `Application\PullRequestCatalogue.cs`, `Application\Wording.cs`, `test\...\SourceConventionsShould.cs`.
- **Release:** the comments are under `src`, so `Version` goes to the next free 0.27.0 preview with a `CHANGELOG.md` line, as for every change there.
- **Out of scope:** any other comment review; deleting state folders from code; multiple Claude accounts beyond naming a session's owner.
