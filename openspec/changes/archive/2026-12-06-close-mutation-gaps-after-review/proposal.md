# Proposal

## Why

A full mutation run of Core on the runner (`mutation.yml` dispatched on the top of the review fix stack, run 47616475955) scored 99.12 % and left 38 mutants: 35 survived and 3 had no coverage, against 8 left at the last full run on 30 November (99.8 %). The stack's tidying deleted read-back tests that were the only check on a few values, step 16 left a wait test that raced the code it checks, and some branches added by the bug steps were tested only in Infrastructure, which Stryker does not run.

**Implement with:** Opus 5.5 at medium effort.

## What Changes

- **Tests for the behaviour the survivors showed untested:** a removal waits on the clock (seen through a clock that reports its first wait, not a race), a cut problem report fills the whole address, a key pressed before the first listing is a command, a closing quote ends a line, two same-named repositories keep the order of their paths, a live `.claude\worktrees` folder of a repository outside the roots is elsewhere, a wizard start with nothing typed has no description, two changed refresh intervals are set apart, every numbered Windows port is refused as a branch, and the description refusal's message.
- **Code that could not be told apart, made plain:** arms the code never reaches throw `UnreachableException`, a guard that cannot fail is removed, a hyphen cut says `is -1`, the heading keys come from their section, a launch request's description is positional, the bell style moves into the only adapter that reads it, and the hidden `claim-tab` command loses a description System.CommandLine never shows.
- **Two marks** for true equivalents, each with its reason.
- **Static survivors** checked by hand (blank the value, run Core's tests): every one but the three fixed above fails a test, so they are stryker-mutator/stryker-net#3742, not gaps.

No behaviour a person can see changes; `skip_specs: true`.

## Impact

- **Implement with:** Opus 5.5 at medium effort.
- **Code:** `src\Source191.Cader.Core` (Application, Domain, Ports), `src\Source191.Cader.Infrastructure\Terminal\TerminalFragment.cs`; tests in `Source191.Cader.Core.Tests` and `TestDoubles`. A version raise and an Internal changelog line, as `src` changes.
