# Design

## Context

See proposal.md for the cost. A `pull_request` run checks out GitHub's merge ref, so `HEAD^{tree}` is exactly what is built. Actions caches are scoped by ref: a run of a pull request reads the caches of its own merge ref, its base and `main`, and `main` never reads a pull request's.

GitHub merges a stack by retargeting each pull request to `main` and merging moments later: #421 was retargeted at 16:23:57 and merged at 16:24:14 on 30 November 2026.

## Goals / Non-Goals

**Goals:** a re-check of an unchanged tree costs seconds; nothing is released that was not built and tested on `main`.

**Non-Goals:** reusing a pull request's build for a release; sharing results between pull requests.

## Decisions

- **A marker in the Actions cache,** keyed `checked-<rid>-<tree>`, saved by each leg after its last step and looked up with `lookup-only`. Alternative: asking the API for an earlier green run and its tree, which needs `actions: read` and does not record the merge ref a run built.
- **Saved only by a run that built.** A documentation-only run passes without building, so a marker from it would let a later run, whose difference from a new base holds code, skip a tree nobody built.
- **Never for a fork or Dependabot.** Their code runs in the job and could save a marker for a tree it has yet to push. `main` always runs everything, so no release depends on a marker.
- **Exact hits only:** `cache-hit` is `true` only for the whole key, and a cache service that is down is a miss, so the failure is a full run.
- **The NuGet key leaves out `src/Source191.Cader/Source191.Cader.csproj`,** which references projects and no packages. If it gained one, runs would download it each time and stay correct. Alternative: hashing with `Version` removed, a script to say the same thing.
- **The stable check is a workflow of its own,** because it needs the `edited` event for a retarget, and that event also fires for a title. In `pipeline.yml` a title edit would cancel a running build, and a job skipped by `if` counts as a passed required check.
- **It compares with `main`, whatever the base.** A pull request above a stable one looks right against its parent, and a retarget comes seconds before the merge.

## Risks / Trade-offs

- [The runner image, Claude Code or the SDK changes between the two runs] → `main` runs everything on the merge, and the nightly contract tests watch the CLI.
- [A marker is evicted] → a full run, as today.
- [`stable-release` red on the upper part of a stack looks like a fault] → its message names the version and the order to merge in, and `check` is a separate result.
- [Until it is a required check, `stable-release` only warns] → an owner step in the pull request.
