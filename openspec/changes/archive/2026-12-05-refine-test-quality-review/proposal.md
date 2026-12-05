# Proposal

## Why

The first full run of `/review-test-quality` (5 December 2026: 334 test files, 137 findings, 218 missed cases, 66 possible bugs) showed where the rule and the skill lead a reviewer and where they leave it to luck. Most possible bugs came from a handful of case families the rule does not name (a narrower catch than the port's failures, success followed by a failing last step, an unreadable file taken for a missing one, duplicates and bad rows from outside, facts gone stale between deciding and acting, real people's text), so a writer is not prompted to test them and a reviewer finds them only by chance. Some weak tests also slipped past the codes' wording: an assertion that can never fail on empty data, a substring check, an expected value computed by the code under test. And the skill had no way to review the whole suite, which the owner asked for on the first day.

## What Changes

- **The rule names the case families that found bugs:** its unhappy-paths bullet names them and points at the skill for the detail, so they are written when a test is written.
- **The rule's checks are sharper:** substring and non-blank assertions count as presence; restated constants and expectations computed by the production code count as wiring; a name must have its condition arranged; a loop of cases in one fact is a Theory; every collaborator gets the fake clock; a test must be able to fail; a fake answers as its port does.
- **The skill gains Q8, "Can fail":** a test that would pass with the behaviour removed (an empty list checked element by element, a harness that never reaches the path).
- **The skill's Q1 to Q7 rows take the patterns the review found,** with Cader examples.
- **The skill's missed-cases section lists the case families** with the class where each found a possible bug, asks that a possible bug be followed through to where it reaches a user, and lists possible bugs first, most harmful first.
- **The skill can review the whole suite:** on request it reviews in nine named passes (one at a time or one subagent each) and merges them with the possible bugs ranked at the top, in place of refusing.

## Capabilities

### New Capabilities

None: the change is contributor guidance and a skill, so it declares `skip_specs: true`.

### Modified Capabilities

None.

## Impact

- **Implement with:** Opus at medium effort; documentation and a skill only, and `Assert-ClaudeContextBudget.ps1` guards the rule's size.
- **Files:** `.claude\rules\test-quality.md` and `.claude\skills\review-test-quality\SKILL.md`.
- **Context budget:** `TabScriptsShould.cs` already loads all but 2 bytes of the 28.7 kB limit, so the rule keeps its size (about 3.65 kB) and the detail goes in the skill, which is not measured.
- **Release:** nothing under `src\` changes, so no version or changelog line.
- **Out of scope:** fixing the 66 possible bugs and 137 findings the review reported (later changes, one stage each); a test or analyser for any check; reviewing the Pester tests; multiple Claude accounts.
