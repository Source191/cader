# Tasks

**Implement with:** Opus 5.5 at medium effort.

## 1. No stable version skipped

- [x] 1.1 `Assert-NoStableSkipped.Tests.ps1`: a stable section `main` lacks under a preview `Version` fails naming it; the stable pull request itself, a preview over a released stable and an older branch pass; two new stable sections fail for the lower one. Verify: red first, then `Assert-NoStableSkipped.ps1` makes `Invoke-Pester test\Scripts` green.
- [x] 1.2 `stable-release.yml` runs it against `main` on every pull request, edits included; MAINTAINING lists it and CONTRIBUTING says how to merge a stack with a stable version in it. Verify: it is green on this pull request.

## 2. A tree checked once

- [x] 2.1 `pipeline.yml`: look up and save the marker in both legs, and one `skip` output for both reasons to skip. Verify: a re-run of this pull request's first run, over the same tree, skips both legs' build, and the first run did not (`check` 383 s, then 20 s).
- [x] 2.2 `checks.md` and CONTRIBUTING describe it. Verify: `Assert-ClaudeContextBudget.ps1 -Root .`.

## 3. A smaller NuGet cache

- [x] 3.1 `pipeline.yml` restores it everywhere and saves it only on a push to `main`, under a key without the tool's csproj; `mutation.yml` reads the same key. Verify: this pull request's runs restore `main`'s cache and save none (`gh api repos/Source191/cader/actions/caches`).

## Owner checks

- Add `stable-release` to `main`'s required checks once this is on `main`.
- After the merge: the push to `main` saves one cache per architecture under the new key.

## Workflow follow-up

- Archive the change in its pull request.
