# Tasks

**Implement with:** Opus 5.5 at medium effort. Step 3 of `openspec\implementation-plan.md`; no compaction.

## 1. The check

- [x] 1.1 `Assert-ChangelogUpdated.Tests.ps1`: an Unreleased entry without `(#n)` at its end fails and is quoted; `(#1)`, `(#1, #2)` and an entry of 0.21.1 without one pass. Verify: red first, `Invoke-Pester test\Scripts`.

## 2. The changelog

- [x] 2.1 Apply design.md's tables. Verify: `Assert-ChangelogUpdated.ps1` passes, and every number in the old Unreleased section that is a merged pull request of the tool is in the new one (a throwaway script compares the two sets; its output goes in the pull request).
- [x] 2.2 CONTRIBUTING says one entry per change, pull requests at its end, and no entry for a fix of something unreleased (extend the entry it fixes). Verify: read it through.

## 3. The release

- [x] 3.1 `Version` 0.22.0; Unreleased becomes `## 0.22.0 - <date>` with an empty Unreleased above. Verify: `Assert-ChangelogUpdated.ps1`, `Write-ReleaseNotes.ps1 -Version 0.22.0` and every check in the plan's Rules.

## Owner checks

- After the merge: `install.ps1` is attached with its attestation and the README's one-liner installs 0.22.0.

## Workflow follow-up

- Archive the change in its pull request and tick step 3.
