# Tasks

**Implement with:** Opus at medium effort; documentation and a skill only, and the budget script checks the rule's size.

## 1. The rule

- [x] 1.1 In `.claude\rules\test-quality.md`, sharpen the presence, wiring, name, Theory and determinism bullets with the patterns the review found, add "able to fail" and a fake's fidelity, and list the case families in the unhappy-paths bullet; verify `.github\scripts\Assert-ClaudeContextBudget.ps1 -Root .` passes. Done: the rule was reworded to stay at its size (3,649 bytes), since `TabScriptsShould.cs` had 2 bytes of budget left; the families are named in one clause and explained in the skill.

## 2. The skill

- [x] 2.1 In `.claude\skills\review-test-quality\SKILL.md`, sharpen Q1 to Q7's "Report it when" with the review's examples and add Q8 "Can fail".
- [x] 2.2 Add the case families, with the class where each found a possible bug, to section 3; ask that a possible bug be followed to the user and ranked first.
- [x] 2.3 Replace section 1's refusal of the whole suite with the nine-pass procedure and the merged report.
- [x] 2.4 Run `/review-test-quality` on one file the first review reported a Q8-shaped test in (`test\Source191.Cader.Core.Tests\Tui\WhatsNewDialogShould.cs`) and check the report uses Q8, lists possible bugs first and edits nothing. Done: it reported `GiveUpdateNowNoHotKeySoASecondUNeverUpdates` as Q8, with a control assertion as the fix; no possible bugs, no file changed. The Skill tool served the copy loaded at session start, so the check followed the edited SKILL.md on disk.

## 3. Checks

- [x] 3.1 Run `openspec validate refine-test-quality-review` and the budget script; both pass. Done: both pass.

## Workflow follow-up

- Open the pull request with Why, Benefit and What changed, then archive the change in it.
- Propose the fixes from the review as separate changes, possible bugs first.
