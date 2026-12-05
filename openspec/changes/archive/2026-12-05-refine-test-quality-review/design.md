# Design

## Context

`.claude\rules\test-quality.md` loads with every test file read; `.claude\skills\review-test-quality\SKILL.md` runs on request and is not measured by `Assert-ClaudeContextBudget.ps1`. The first full review ran nine passes in parallel and merged them by hand into `Documents\Vantage\cader-test-quality-review-2026-12-05.md`. Most of its possible bugs fell into six families: a narrower catch than the port's failures (`LaunchService`, `OriginPruner`, `BaseFetches`, `EditorLocator`, `JsonFileStore.TryDelete`); success then a failing last step reported as failure (`StartSessionHandler`, `RenameSessionHandler`, `WorktreeRemover`, `UpdateCheck`); an unreadable file taken for a missing one and then overwritten (`JsonFileStore`); duplicates, bad rows or cycles from outside (`SessionsViewState`, `ClaudeAgentsListing`, `PullRequestListingJson`, `ProcessTree`); stale facts between deciding and acting (`DeleteSessionHandler`, `ProcessRegistry`, `WorktreesView`); and real people's text (surrogate pairs, long names in fixed-width dialogs, line breaks, a drive root).

## Goals / Non-Goals

**Goals:**
- A test writer reading the rule is prompted to write the cases that found bugs.
- A reviewer following the skill reports the weak patterns the first review had to argue into Q2, Q3 and Q5, and finds the same case families every time.
- A whole-suite review is a defined procedure with one merged report.

**Non-Goals:**
- Fixing what the review found.
- Mechanical checks (an analyser for `ShouldContain` of a digit, a banned `TimeProvider.System` in Core.Tests): each needs judgement or is a later change.

## Decisions

- **The rule stays the same size; the families' detail goes in the skill.** `TabScriptsShould.cs` loads five rules and had 2 bytes of its 28,672-byte budget left, so the rule cannot grow. It is reworded tighter to carry the sharper checks and names the six families in one clause, pointing at the skill's section 3, which explains each with the class where it found a possible bug. Found while implementing; the first plan let the rule grow by about 1.5 kB.
- **A new Q8 rather than widening Q2.** "Could this test fail at all" (an empty list, a hotkey harness that never delivers keys, an arranged condition that is not arranged) is a different question from "does it assert values"; Q2 asks about the assertion, Q8 about the data and harness. The alternative, folding it into Q5, would hide a test that never fails behind a naming complaint.
- **Exact duplicates are Q6.** Two facts with identical arrange and act are the limiting case of copies; the fix is deletion, stated in the row.
- **Whole suite in nine passes.** The skill keeps its refusal to judge 330 files in one pass, but on an explicit request it now names the nine passes the first review used (Domain; Application root split at `RequiredProgramsShould`; Actions; Diagnostics with Detail, Effects, Reporting and TerminalSetup; Launch with Views; Tui with Architecture, TestDoubles and PortTypes; Infrastructure split at `MachineWidePingsDefinition`, with Contract in the second half) and how to merge them. Running each as a subagent is allowed only when the person asked for it, as Claude Code's rules require.
- **Possible bugs first and followed through.** The merged report was most useful ranked by harm; the skill now orders possible bugs first within Missed cases, by what a user would lose, and asks the reviewer to follow each to where it reaches the user and say "unverified" when it could not.

## Risks / Trade-offs

- [A longer rule costs context in every test session] → one added line per family and short clauses elsewhere; the budget script holds it.
- [Case families become a checklist read mechanically] → the skill keeps "read the production code in full" as the method and the families as prompts, not as the only cases.
- [Q8 overlaps Q5] → Q5 is about the name, Q8 about whether the body can fail; a row names one code, the stronger.
