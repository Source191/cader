# Tasks

**Implement with:** Opus 5.5 at medium effort.

- [x] 1.1 Read the runner's full run and compare its survivors with the last full run on `main`. (done: 99.12 %, 38 left against 8 on 30 November.)
- [x] 1.2 Check each static survivor by hand: blank the value and run Core's tests. (done: all but three fail a test, so they are stryker-net#3742.)
- [x] 2.1 Add the tests the survivors showed missing. (done.)
- [x] 2.2 Make plain the code no fact can tell apart from its mutant, or mark a true equivalent with its reason. (done; two marks, RefreshChange and ReleaseNotes.None.)
- [x] 2.3 Prove the kills with a Stryker run scoped to the changed files. (the scoped run was stopped for low memory, so each of the 13 mutants was applied by hand instead; every one fails its test.)
- [x] 3.1 Raise the version, add the changelog line, and run the checks. (done: 0.27.0-preview.16, as #482 took .15; all checks passed.)
- [x] 3.2 Archive the change. (archived in #476.)
