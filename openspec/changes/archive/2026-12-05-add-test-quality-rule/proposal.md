# Proposal

## Why

Nothing tells Claude, or a contributor, what makes a Cader test worth keeping, so weak tests get through review and are copied by the next change: tests that wait a fixed time and then assert that something is still unfinished, tests copied to change one value, and tests that only check nothing was thrown. Stryker shows which lines no test would catch breaking, but only for Core and only after a release, and it cannot say which case nobody thought of. The rule against mocking libraries also forces a hand-written fake even where a substitute would give a shorter, clearer test.

## What Changes

- **A test-quality rule:** `.claude\rules\test-quality.md`, loaded whenever a test file is read, lists what every test must do (assert behaviour, test decisions rather than wiring, never test the test double, a name that matches its body, a Theory rather than copies, edges, unhappy paths, determinism, listening to the test) and Cader's preferences (sociable tests, Shouldly, `FakeTimeProvider`, `<Subject>Should` names), and points at mutation testing for the evidence.
- **A review-test-quality skill:** `.claude\skills\review-test-quality\SKILL.md`, a read-only review of the tests changed on a branch (or the files named) against the rule, with Cader's own codes, exceptions and report format, and a judgement of the cases each tested class has missed, beyond what coverage and mutation testing find.
- **Mocking libraries allowed:** NSubstitute where a hand-written fake would be worse; hand-written fakes in `TestDoubles` stay the default wherever they are as simple and give a better test. CLAUDE.md, CONTRIBUTING.md and the TestDoubles README stop saying "never a mocking library". No package is added until a test needs one.

## Capabilities

### New Capabilities

None: the change is tooling and contributor guidance, so the change declares `skip_specs: true`.

### Modified Capabilities

None.

## Impact

- **Implement with:** Opus at medium effort; documentation and a skill only, with `Assert-ClaudeContextBudget.ps1` guarding the rule's size.
- **Files:** `.claude\rules\test-quality.md` and `.claude\skills\review-test-quality\SKILL.md` (new); `CLAUDE.md`, `CONTRIBUTING.md`, `test\Source191.Cader.TestDoubles\README.md` (edited).
- **Context budget:** a test under `Infrastructure.Tests\Contract` loads about 21.6 kB of rules today; the new rule adds about 3 kB, inside the 28.7 kB budget. No file under `src` loads it.
- **Release:** nothing under `src\` changes, so no version or changelog line.
- **Out of scope:** fixing what the first review finds (the fixed-time waits in the in-memory suite, the copied facts, the bare `ShouldNotThrow` assertions), which is a later change; adding NSubstitute to a test project; reviewing the Pester tests in `test\Scripts`; multiple Claude accounts.
