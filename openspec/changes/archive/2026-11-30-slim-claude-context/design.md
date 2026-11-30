# Design

## Context

See proposal.md, Why, for the figures. A rule loads when a file its `paths` match is read and stays until a compaction, which drops it until such a file is read again, while `CLAUDE.md` is read again. So what must hold everywhere belongs in `CLAUDE.md`, and what is needed at one file belongs in a rule that matches that file.

## Goals / Non-Goals

**Goals:** the same guidance at the moment of editing, for fewer tokens. **Non-Goals:** the smallest possible files.

## Decisions

- **Measure first:** the script that gave the figures becomes part of `Assert-ClaudeContextBudget.ps1` (git's tracked files against each rule's globs), so the target is checked rather than claimed. Globs are matched as Claude Code documents them: `**` any folders, `*` within one.
- **What stays in `CLAUDE.md`:** the working rules, the security invariants, the three Claude CLI prohibitions and the list of rules. A line that only names an analyser or a test that fails by itself shrinks to a list of those names: the failure says the rest.
- **Cut order for each rule:** text another rule repeats; evidence (dates, run numbers, what was tried); history ("used to"); then wording. A fact's statement is never reworded in the same commit that moves it, so a review can follow both.
- **Every glob change is checked both ways:** files that lose a rule are listed in the pull request by rule, with why each does not need it.
- **28 KB and 9 KB** are about 60% of today's worst and average; if a file cannot get under without losing guidance, the limit is raised and the reason recorded, not the guidance cut.

## Risks / Trade-offs

- [A rule no longer loads where it was needed] → the both-ways list, and the conventions are held by tests either way.
- [Claude Code's glob matching differs from the script's] → the budget is a guard on size, not a proof of loading; `/context` in a session confirms a few files by hand.
