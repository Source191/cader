# Design

## Context

Branch protection requires a check named `check`. GitHub reports a job skipped by `if`, or by a failed `needs`, as a passed required check.

## Goals / Non-Goals

**Goals:** a shorter wait for `check`; no new way for it to pass.

**Non-Goals:** fewer runner minutes: the jobs each set up for themselves, and a public repository's runners are free.

## Decisions

- **`check` runs with `if: always()` and a tested script.** Without `always()` it would be skipped when a job it needs fails or is cancelled, which counts as a pass. `Assert-JobsPassed.ps1` wants `gate` to have succeeded and every other job to have succeeded, or to have been skipped when `gate` said so; any other result, a cancelled one included, fails.
- **`gate` first, on Ubuntu.** Its scripts are pwsh and git, it starts sooner there, and whole jobs are skipped instead of each step. `check` is on Ubuntu too: a cache marker is read only by the operating system that saved it.
- **`check` saves the marker,** one per tree in place of one per architecture, after the script passes and only when the jobs ran.
- **`tests` builds the solution,** so warnings anywhere still fail. `package` builds only what it ships and the smoke check's driver.
- **`release` needs `check` and `gate`,** so it follows the same rule; its zips still come from `package` on `main`.

## Risks / Trade-offs

- [Nine jobs a run in place of four] → within GitHub's 20 at once for one or two pull requests; a stack pushed all at once would queue.
- [The Dependabot bump now runs on Ubuntu] → its scripts name no Windows path and git normalises line endings; the owner checks the next Dependabot pull request.
- [A job added later and left out of `check`'s needs would not block] → the script's list comes from `needs`, and a comment at the job says so.
