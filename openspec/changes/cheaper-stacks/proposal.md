# Proposal

## Why

Branch protection asks for branches up to date with `main`, so every pull request of a stack is updated and checked again after the one below it merges. Those runs check a tree that has already passed: on 30 November 2026 the three compared (`c-refine-1`, `c-refine-3`, `c-refine-9`) each had the tree of their branch's earlier green run, and each took about 5 to 6 minutes. The NuGet cache makes it worse: `Version` is part of its key, so almost every pull request saves about 1.1 GB, and on that day the repository held 10.24 GB against GitHub's 10 GB limit, which evicts entries `main` needs.

Merging only the top of a stack is quicker, but a push to `main` releases only the `Version` at its tip, so a stable version below the top is never released and nothing says so.

**Implement with:** Opus 5.5 at medium effort: workflow changes whose failure modes are worked out in design.md.

## What Changes

- **A tree checked once per pull request:** a run whose merge tree this pull request has already passed skips the build, the tests, the zip and the smoke check. The version, changelog and context budget checks still run, because they depend on the base.
- **A smaller NuGet cache:** only a push to `main` saves it, and its key no longer holds the tool's csproj, whose only change in most pull requests is `Version`.
- **No stable version skipped:** a new workflow, `stable-release`, fails a pull request that would bring a stable section of `CHANGELOG.md` to `main` under any other `Version`.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None: tooling only (`skip_specs`).

## Out of scope

- Turning off "require branches to be up to date": it stops two pull requests shipping one version.
- Skipping anything on `main`, on a fork's pull request or on Dependabot's.
- The `handoff` job, which never blocks a merge.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `pipeline.yml`, `mutation.yml` (its copy of the cache key), a new `stable-release.yml`, `Assert-NoStableSkipped.ps1` and its Pester tests, `checks.md`, CONTRIBUTING and MAINTAINING.
- **A skipped run uploads no zip:** the one to try is the earlier run's, built from the same tree.
- **Pull requests above an unmerged stable one show `stable-release` red** until it merges and they are updated.
