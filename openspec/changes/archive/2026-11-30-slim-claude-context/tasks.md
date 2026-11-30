# Tasks

**Implement with:** Opus 5.5 at high effort. Step 9 of `openspec\implementation-plan.md`; compact only where it says. A commit per rule.

## 1. The budget

- [x] 1.1 `Assert-ClaudeContextBudget.Tests.ps1`: a tracked file matched by rules over the limit fails naming the file, its rules and their sizes; an average over the limit fails; `**`, `*` and an exact path match as documented. Verify: red first, with the final limits, so the script fails on today's rules (52 breaches: 14,166 bytes on average, 47,041 at worst) until section 2 is done.

## 2. The rules

- [x] 2.1 `console-screen.md` and `console-refreshing.md`: dialogs and the Config tab to rules of their own, paths narrowed. Verify: the script's figures, and the both-ways list.
- [x] 2.2 `terminal-gui.md`: drawing apart from input and dialogs. Verify: as 2.1.
- [x] 2.3 `effects-and-views.md` and `security.md`: paths narrowed, repeats cut. Verify: as 2.1.
- [x] 2.4 `windows.md`, `installing.md` and `claude-code.md` split the same way; the other six stay as they are, because no file that loads them is near a limit and none of their evidence needed moving. Verify: as 2.1, and every bullet found word for word before and after, but for the pointers between rules.

## 3. CLAUDE.md

- [x] 3.1 Cut to about 7.5 KB (7.8 KB); the rule list matches the files. Verify: every bullet removed is named in the pull request with where it is now said.
- [x] 3.2 `openspec\config.yaml`'s context: install kinds corrected, repeats cut. Verify: `openspec validate --changes --strict`.

## 4. The end

- [x] 4.1 The limits set to 28 KB and 9 KB. Verify: `Assert-ClaudeContextBudget.ps1 -Root .`, and every check in the plan's Rules.
- [x] 4.2 Delete `openspec\implementation-plan.md`. Verify: `git grep implementation-plan -- ':!openspec/changes/archive'` finds nothing.

## Owner checks

- In a fresh session, read `TableBody.cs` and `TabScripts.cs` and look at `/context`.

## Workflow follow-up

- Archive the change in its pull request.
