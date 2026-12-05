---
name: review-test-quality
description: Review Cader's C# tests for quality, checking that every test proves behaviour (real assertions on real outcomes, no wiring tests, no doubling of the class under test, names that match bodies, Theories instead of copies, no fixed-time waits in the in-memory suite, tests that can fail) and judging which cases each tested class has missed, possible bugs first, then report each improvement with a fix. Read-only. Use after writing or changing tests, before raising a pull request, or when asked to "review the tests", "review all the tests", "check test quality", "what cases are missing" or "are these tests any good".
argument-hint: "[test files or folders; defaults to tests changed on this branch]"
allowed-tools: Read, Grep, Glob, PowerShell(git diff:*), PowerShell(git merge-base:*), PowerShell(git status:*), PowerShell(git ls-files:*), Bash(git diff:*), Bash(git merge-base:*), Bash(git status:*), Bash(git ls-files:*)
---

# Review test quality

A good test fails when behaviour breaks and says clearly what broke. Review Cader's tests and report where they fall short and which cases nobody wrote. **Do not edit any file.** The report is the output; improving the tests is a separate step.

The checks below apply `.claude\rules\test-quality.md`, which loads with the first test file read and also holds the preferences not repeated here; a change to one usually needs the other.

## 1. Choose the files

- If paths were given in the arguments, review the `.cs` test files under them.
- Otherwise review the test files changed on this branch plus uncommitted changes, keeping only `test/**/*.cs`. Find the base with `git merge-base HEAD origin/main`, else `main`; if neither exists, or HEAD is main itself, use only the uncommitted changes from `git status --porcelain`. Then list `git diff --name-only <base>` and the uncommitted changes.
- If that finds nothing, ask which project or folder to review, offering `test\Source191.Cader.Core.Tests\Domain`, `...\Application`, `...\Tui` and `test\Source191.Cader.Infrastructure.Tests`, or the whole suite.
- **The whole suite** (over 330 test files) is too much to judge well in one pass. When it is asked for, review it in these nine passes, each with sections 2 to 6 in full: (1) `Core.Tests\Domain`; (2) the files directly in `Core.Tests\Application` up to `RequiredProgramsShould.cs` and (3) from `RunningEffectsShould.cs`; (4) `Application\Actions`; (5) `Application\Diagnostics`, `Detail`, `Effects`, `Reporting` and `TerminalSetup`; (6) `Application\Launch` and `Views`; (7) `Core.Tests\Tui`, `Architecture`, `TestDoubles`, `PortTypes` and the files directly in `Core.Tests`; (8) the files directly in `Infrastructure.Tests` up to `MachineWidePingsDefinition.cs` and (9) the rest with `Contract`. Run them one after another, or one subagent each only when the person asked for agents, and write each report to a file. Then merge them into one document: the test run's result, a table of each pass's counts, every possible bug ranked by what a user would lose (work, a setting, the wrong process, a crash, a wrong row, words), then each pass's report. Merge a possible bug two passes found into one row.
- Leave out `test\Scripts` (Pester), `Source191.Cader.NoisyEditor` and `Source191.Cader.ParentStandIn` (stand-in programs, not tests).

Skip files with no test methods (`Eventually`, `TestProcesses`, the fakes in `Source191.Cader.TestDoubles`), but read them when a test depends on them, so you judge what a helper such as `ShouldHold` or `UntilAsync` really asserts.

## 2. Review each test method

A test method is one marked `[Fact]` or `[Theory]`. Read the whole method, any setup it relies on (constructor, fields, `IAsyncLifetime`) and the production code it calls.

| Code | Quality check | Report it when |
|---|---|---|
| Q1 | Asserts something | The test calls code but asserts nothing: no Shouldly `Should*`, no NSubstitute `Received`, and no helper that asserts. |
| Q2 | Asserts behaviour, not just presence | The only assertions are `ShouldNotBeNull`, `Should.NotThrow`, `ShouldNotBeNullOrWhiteSpace`, a substring that most wrong answers also hold (`ShouldContain("5")` for a sentence with an exit code), `ShouldBeOfType` of a record whose fields carry the words the user sees, or a count, while the behaviour produces values that could be checked: the outcome record's fields, the effects returned, the state left in a fake or on disk. |
| Q3 | Tests decisions, not wiring | It checks only what the compiler or framework guarantees: a value given to `From` or a constructor read back with no logic in between, a constant or a list of constants restated (`RefreshTimesShould.HoldEveryTime`), `ToString` returning `Value`, record equality, or `Composition`'s wiring; or its expected value is computed by the production function the code under test calls (`Palette.ForState` to check `RowColour`), so any change to that function passes. |
| Q4 | Never tests the test double | The class under test is itself faked or substituted, or the test asserts a value it told a fake to answer and nothing the code decided. |
| Q5 | Name matches body | The name claims behaviour the body does not check or does not arrange (a "newest" the data does not make newest, "any folder" with one folder, a clock advanced before the call it should make late), checks something different, or sits in a class whose subject it never calls. |
| Q6 | One Theory, not copies | Two or more facts have the same arrange-act-assert shape, differ only in literals, and their names describe one rule with different data; a fact that loops over its cases with `foreach`; or two facts with identical arrange and act, where the fix is to delete one. |
| Q7 | Deterministic | A `Core.Tests` test waits a fixed time (`Task.Delay`, `Task.WhenAny` with a delay) to prove something has not happened, reads the real clock or gives a collaborator `TimeProvider.System` (a real `GitCli` with a time-based cache), or depends on static state another test changes. |
| Q8 | Can fail | The test would stay green with the behaviour removed: it checks each item of a list that can be empty on the machine it runs on (a contract test with no sessions), presses a key in a harness that may never deliver keys, or arranges data in which the code's branch is never taken. Say what to add so it must fail: a seeded item, a control assertion that the harness does deliver a key, the data that takes the branch. |

## 3. Judge the missed cases

This is the part coverage and Stryker cannot do: they show whether written code runs, not whether a case was thought of. For each class under test in the files reviewed, read its production code in full and list what can happen there: each branch and early return, each limit, each parse or validation failure, each exception a port can throw, cancellation, a repeat of the same action, and two calls at once where the class can be reached from a refresh and a key together. Then check which of those the class's tests (all of them, not only the files reviewed: `Grep` for the class name under `test`) already cover.

The first full review (5 December 2026) found most of its possible bugs in six families. Check each in every class, as well as reading the code:

- **Every failure a port throws:** a `catch` that names `GitException` or `IOException` while the port can also throw `ProcessTimedOutException`, `Win32Exception`, `InvalidOperationException` or `UnauthorizedAccessException`, which then escape as a crash or a generic failure (`LaunchService`, `OriginPruner`, `BaseFetches`, `EditorLocator`, `JsonFileStore.TryDelete`).
- **Done, then a last step fails:** the real work succeeded and a later step threw, so the outcome says failed and a retry repeats the work (a session started but its tab refused in `StartSessionHandler`; a folder deleted but the prune failed in `WorktreeRemover`; a release found but its record not written in `UpdateCheck`).
- **Unreadable is not missing:** a locked, refused or malformed file read as absent, after which the next save writes defaults over what was there (`JsonFileStore`'s config and accounts).
- **Outside data is untidy:** two rows with one id (`ToDictionary` in `SessionsViewState`), one bad or `null` row failing a whole listing (`ClaudeAgentsListing`, `PullRequestListingJson`), a cycle of parent ids (`ProcessTree`), the same root saved twice, a fork's branch with a local branch's name.
- **Facts go stale:** what was decided no longer holds when acting: a process id reused before it is ended (`ProcessRegistry`), a second session started in a worktree being removed (`DeleteSessionHandler`), a row changed while its dialog was open (`WorktreesView`).
- **People's text:** an emoji cut in half (`TextFit`, `DetailLayout`), a realistic long branch or repository name in a fixed-width dialog (`Confirm`, `NameDialog`), a line break in a one-row label, a drive root or a device name as a folder name, a quoted argument through a save and a read.

Report each case no test covers, as a row with the production line that makes it possible and the test to add, named in the `<Behaviour>` style. Prefer cases that could hide a bug a user would see: a wrong row, a lost setting, a folder deleted or kept wrongly, the wrong process ended, a hang, a crash. When a case points at a bug (the code looks wrong for it, not only untested), follow it to where a user meets it (the caller that catches or does not, the screen or file it reaches), say what they would see, and mark it **Possible bug**; write "unverified" in the row when you could not follow it all the way or confirm how Windows, git or Claude Code behaves.

Do not report a case the type system or an architecture test already rules out (null inside the solution, an unnamed enum member in a closed switch), or one a guard reports before the code runs.

## 4. Advisory

Reported separately and not counted as findings:

| Code | Preference | Report it when |
|---|---|---|
| A1 | Sociable tests | A test doubles a type that is not a port (anything outside `Source191.Cader.Core\Ports` and the infrastructure seams such as `TimeProvider` and `HttpMessageHandler`), or uses NSubstitute where the port's fake in `TestDoubles` would do. |
| A2 | Listen to the test | Setup is heavy, or the test reaches private state by reflection or `InternalsVisibleTo`, in a way that points at a design problem in the production code. |

## 5. Already good; do not report

- **One assertion per test:** several small facts that each check one outcome of the same act are a deliberate style.
- **Separate facts with different rules:** facts whose names each state a different rule (`SolutionFinderShould`'s preferences) are not Q6 copies.
- **Pinned wording and diagnostics:** asserting exact `Wording` text, a `DiagnosticEvent` or a tab's script is behaviour; the screen, the log and the hand-off depend on it.
- **Absence checks:** `ShouldNotContain`, `ShouldBeEmpty` and a fake's empty `CapturedRequests` assert behaviour.
- **Swallowed failures:** `Should.NotThrow` where swallowing the failure is the behaviour (`ConsoleRecoveryShould`, `ProcessRegistryIntegrationShould`'s "leave alone" facts), unless something it left could also be checked (then Q2).
- **Fidelity tests of fakes:** `Core.Tests\TestDoubles\*Should` checks that a fake behaves like its real port.
- **Architecture and contract tests:** reflection in `Architecture`, and the opt-in `Contract` tests against the installed Claude CLI.
- **Real waits against real things:** `Infrastructure.Tests` waiting through `Eventually`, a `Task.Delay` for a file system's time resolution (`GitCliStatusShould`), and real process or file times there.
- **Skips:** `Assert.Skip`, `SkipWhen` and `SkipUnless` for a missing CLI or symbolic-link rights.

When unsure, report the finding and say why you are unsure, rather than staying silent.

## 6. Report

Finish every search and read before you write the report; do not leave any search running in the background. The report is your final message, complete in one piece, in exactly this structure, so a person can act on it and a script can read the last line. Give paths with backslashes, as Windows shows them.

```
## Test quality findings

| File:line | Test | Code | Why | Suggested fix |
|---|---|---|---|---|
| test\<project>\<File>.cs:<line> | <TestMethod> | Q<n> | <what falls short, in one sentence> | <the specific change to make> |

Key: <each Q code used above with its check name, for example "Q2: asserts behaviour, not just presence; Q6: one Theory, not copies">

## Missed cases

| Class under test | Production line | Missing case | Test to add |
|---|---|---|---|
| <Class> | src\<project>\<File>.cs:<line> | <the case, in one sentence; "Possible bug:" first when the code looks wrong for it> | <TestClass>.<BehaviourName> |

## Advisory

| File:line | Test class | Code | Why | Consider |
|---|---|---|---|---|

Key: <each A code used above with its preference name>

## Summary

<two or three sentences: how many files, tests and classes under test were reviewed, any possible bugs, and the most valuable improvement>

TEST-QUALITY-FINDINGS: <number of Q rows> MISSED-CASES: <number of missed-case rows> ADVISORY: <number of A rows>
```

If a section has nothing, keep its heading, write "None" under it and omit its Key line; with nothing at all, end with `TEST-QUALITY-FINDINGS: 0 MISSED-CASES: 0 ADVISORY: 0`. For Q6, list every test in the group in one row. In Missed cases, list the **Possible bug** rows first, the most harmful first, then the rest; the summary names the possible bugs.
