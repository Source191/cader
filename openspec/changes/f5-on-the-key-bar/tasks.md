# Tasks

**Implement with:** Sonnet 5.5 at medium effort. Step 7 of `openspec\implementation-plan.md`; no compaction. Each task is red, green, refactor, with a commit per step.

## 1. The key bar

- [ ] 1.1 `WordingOfKeyBarShould`: each tab's second row has F5 Refresh before / Filter and fits 120 columns for every row kind; `WordingShould`'s fact that F5 is off the bar is turned round. Verify: the tests.
- [ ] 1.2 `KeyBarShould`: at 80 columns F5 goes before ? Help and q Quit do. Verify: the test.
- [ ] 1.3 A click on it raises `RefreshShownTab`, with a filter being typed too. Verify: the console's key bar fact.

## 2. Around it

- [ ] 2.1 User guide, `effects-and-views.md` (F5 is no longer help only), the smoke script's expected bar. Verify: `dotnet run -- smoke <exe> <folder>` from `tools\HeadlessTerminal`.
- [ ] 2.2 `tools\New-ReadmeScreenshot.ps1` remakes both images over the made-up scene. Verify: look at them.
- [ ] 2.3 `Version` and the CHANGELOG line. Verify: every check in the plan's Rules.

## Workflow follow-up

- Archive the change in its pull request and tick step 7.
