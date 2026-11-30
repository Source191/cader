# Tasks

**Implement with:** Sonnet 5.5 at medium effort. Step 7 of `openspec\implementation-plan.md`; no compaction. Each task is red, green, refactor, with a commit per step.

## 1. The key bar

- [x] 1.1 `WordingOfKeyBarShould`: each tab's second row has F5 Refresh before / Filter and fits 120 columns for every row kind; `WordingShould`'s fact that F5 is off the bar is turned round. Verify: the tests.
- [x] 1.2 `KeyBarShould`: at 80 columns F5 goes before ? Help and q Quit do. Verify: the test.
- [x] 1.3 A click on it raises `RefreshShownTab`, with a filter being typed too. Verify: the console's key bar fact.

## 2. Around it

- [x] 2.1 User guide and `effects-and-views.md` (F5 is no longer help only). The smoke script names keys by their hints, so it needs no change. Verify: the smoke check in CI.
- [x] 2.2 The README images are remade in step 8, which changes both again. Verify: step 8's task 6.1.
- [x] 2.3 `Version` and the CHANGELOG line. Verify: every check in the plan's Rules.

## Workflow follow-up

- Archive the change in its pull request and tick step 7.
