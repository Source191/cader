# Tasks

**Implement with:** Opus 5.5 at high effort. Step 9 of `openspec\implementation-plan.md`; compact only where it says. A commit per rule.

## 1. The budget

- [ ] 1.1 `Assert-ClaudeContextBudget.Tests.ps1`: a tracked file matched by rules over the limit fails naming the file, its rules and their sizes; an average over the limit fails; `**`, `*` and an exact path match as documented. Verify: red first, with the limits set to today's figures so the script passes.

## 2. The rules

- [ ] 2.1 `console-screen.md` and `console-refreshing.md`: dialogs and the Config tab to rules of their own, paths narrowed. Verify: the script's figures, and the both-ways list.
- [ ] 2.2 `terminal-gui.md`: drawing apart from input and dialogs. Verify: as 2.1.
- [ ] 2.3 `effects-and-views.md` and `security.md`: paths narrowed, repeats cut. Verify: as 2.1.
- [ ] 2.4 The other nine: repeats and evidence moved. Verify: as 2.1, and each moved fact found in `docs\verified-facts` by its own words.

## 3. CLAUDE.md

- [ ] 3.1 Cut to about 7.5 KB; the rule list matches the files. Verify: every bullet removed is named in the pull request with where it is now said.
- [ ] 3.2 `openspec\config.yaml`'s context: install kinds corrected, repeats cut. Verify: `openspec validate --changes --strict`.

## 4. The end

- [ ] 4.1 The limits set to 28 KB and 9 KB. Verify: `Assert-ClaudeContextBudget.ps1 -Root .`, and every check in the plan's Rules.
- [ ] 4.2 Delete `openspec\implementation-plan.md`. Verify: `git grep implementation-plan -- ':!openspec/changes/archive'` finds nothing.

## Owner checks

- In a fresh session, read `TableBody.cs` and `TabScripts.cs` and look at `/context`.

## Workflow follow-up

- Archive the change in its pull request.
