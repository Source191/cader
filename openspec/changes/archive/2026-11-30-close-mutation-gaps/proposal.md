# Proposal

## Why

The weekly full mutation run on `main` at `998b36e7` (run 46305678037) scored 98.55 %, below the previous full run's 99.41 %, and left 49 mutants that survived and 7 with no covering test in Core, all listed on the mutation issue (#388). The release runs since 0.22.0-preview.55 failed under the strict release rule on the same mutants, so a red run says nothing new. Some are behaviour no fact holds (refresh timing, a branch lookup that throws, a key bar cut to the width), some are code that cannot be told apart from its mutant (a guard for a state that never happens, a counter that only needs to differ), and four sit in static initialisers, which Stryker's test runner cannot judge. `RunningLoads.IsRunning` has no caller outside its tests.

## Benefit

- **Maintainers:** the weekly and release mutation runs go green again, so a red one means a real gap in a new change.
- **Behaviour:** rules the code already has are held by facts: which pull request refreshes are timed, a branch lookup that fails, a creation git cannot read, the edges of the key bar, the wizard's fit and the list's next match, the worktree scan's reads and the folder groups of the sessions table.
- **Code:** guards for states that never happen, and values no behaviour depends on, are simpler, so nothing needs a Stryker mark.

## What Changes

- **Facts** for each mutant whose behaviour a test can show, in the fixture of the type that holds it (tasks.md names each).
- **Rewrites** where the mutant cannot be told apart: `WorktreeRemover` asks whether a branch is merged only for one it created on a branch (no check of the owner, which a row removed through git always has); `ChangeWatches` starts no watch once disposed instead of clearing its table; `DetailRequests` hands out a fresh object as a rest's ticket instead of counting; `TerminalGuiBridge` reads the stack with `new StackTrace()` and `Array.Find`, and a missing namespace with a pattern; `KeyBar.FittedTo` always builds the bar; `BaseFetches` and `UpdateChannels` fall through from their catch blocks; `PullRequestCatalogue` groups by the checkout itself; a `StaleRepositories` mark takes the latest stamp's number, so a mark made just after a stamp shares it; `WorktreeInventory` reports the rows of every merged read, keeps the later layout by the larger stamp, leaves a linked worktree with an unreadable path out of its disc check and keeps only a layout it read itself; `Wording` throws for a fetch with no remote branch, which `LaunchSteps` never makes; `ReleaseNotes` (from #409) knows the Unreleased heading by its word alone.
- **Static initialisers:** `LaunchStep.None`, `ClaudeCodeSupport.Minimum`, `EditorChoice.VsCode` and `RepositoryBranches.Unread` become computed properties, so a fact can kill their mutants.
- **Removed:** `RunningLoads.IsRunning`; its facts ask `TryReserve` instead.

Out of scope:

- The 62 Accepted static mutants and the two Equivalent marks already in Core.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. No requirement changes; the change declares `skip_specs: true`.

## Impact

- **Implement with:** Claude Opus 5.5 (`claude-opus-5-5`) at medium effort: facts for mutants already located, and small rewrites.
- **Code:** Core only, and `DetailReader` in the Tui for the ticket's type.
- **Version and changelog:** 0.22.0-preview.75 and an Internal line.
