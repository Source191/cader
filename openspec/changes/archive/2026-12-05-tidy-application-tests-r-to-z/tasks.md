# Tasks

**Implement with:** Sonnet 5.5 at high effort.

- [x] 1.1 Replace the fixed waits with signals and give every `GitCli` the fake clock. (done.)
- [x] 1.2 Fix the Q5 names: `ScreenLoopShould`, `StatusTonesShould` (two), `UpdateCheckShould`. (done.)
- [x] 1.3 Fix the Q2, Q3 and Q6 rows: `SharedSnapshotShould`, `SettingsFileShould` (two), `UpdateCheckShould`, `WorktreeInspectorShould`, `WordingOfScreensShould`. (done; the interval inequality moved to `UserConfigShould`.)
- [x] 2.1 Add the pass's missed cases that are not bugs; a new test that fails goes under "Found later". (done for 13 of 22; two went under "Found later", three need an owner decision, `WordingOfConfig`'s newest cases were already covered, and six are left for a later pass: listed in #468.)
- [x] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests. (all passed.)
- [x] 2.3 Archive the change and tick step 15. (archived in #468.)
