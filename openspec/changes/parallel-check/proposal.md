# Proposal

## Why

`check` took a median of 337 s over 25 full runs on 30 November 2026, because one job does everything in turn: restore, build, tests, Pester, whitespace, publish, zip and smoke check. Pester, the whitespace check and the publish need nothing the tests make.

**Implement with:** Opus 5.5 at medium effort: branch protection reads one of these jobs, and design.md says how it can wrongly pass.

## What Changes

- **`gate`:** the version, changelog and context budget checks, the skip for a tree that has passed or a documentation-only change, and the release version, once.
- **`tests`, `scripts` and `package`:** side by side after it. `package` is a matrix of both architectures.
- **`check`:** the name branch protection requires, now a short job that passes only when every other one did what it should.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None: tooling only (`skip_specs`).

## Out of scope

- Sharing one build between jobs: uploading and downloading it costs about what it saves.
- Splitting the tests over runners.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `pipeline.yml`, the `build-test-pack` action (replaced by `setup-build`, `start-claude-code-install` and `finish-claude-code-install`), a new `Assert-JobsPassed.ps1` and its Pester tests, the comments that name the action, `checks.md`, CONTRIBUTING and MAINTAINING.
- **A failing Arm build blocks a merge.** It did not before, and the merge then released nothing.
