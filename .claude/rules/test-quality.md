---
paths:
  - "test/**/*.cs"
---

# Test quality

A test earns its place by failing when behaviour breaks. A green suite of weak tests gives false confidence, costs CI time and is copied by the next change. Every test should:

- **Assert something:** Sonar's S2699 reports a test with no assertion, and the build fails on it.
- **Assert behaviour, not just presence:** `ShouldNotBeNull()` or `Should.NotThrow` on its own rarely proves anything. Assert the values that matter: the outcome record, the effects a reducer returns, the state left behind. Not throwing is the behaviour only where the code must swallow a failure; then also assert what it left (the file gone, the line kept).
- **Test decisions, not wiring:** test what the code decides (branches, parsing, validation, ranking, state transitions), not what the compiler or framework guarantees (a constructor argument read back, record equality, `Composition`'s wiring). Test that `WorktreeSlug` refuses text with no letters or digits, not that `FolderPath.From` returns the path it was given.
- **Never test the test double:** never fake or substitute the class under test, and never assert a value you told a fake to answer. A `TestDoubles\*Should` fact that checks a fake behaves like the real port is allowed.
- **Have a name that matches its body:** the name says exactly what the body checks.
- **Be one Theory, not copies:** a `[Theory]` with `[InlineData]` or `TheoryData`, not a fact copied to change one value. Facts whose names each state a different rule stay apart.
- **Cover the edges:** for each limit, the minimum and maximum, one below and one above, plus empty and blank text where they can occur. Null only where a value arrives from outside (`values-and-null.md`).
- **Cover the unhappy paths:** invalid input, a failing program or file, cancellation, and the same action twice or two refreshes at once, not only the happy path.
- **Be deterministic and independent:** no shared mutable state and no reliance on order. `Core.Tests` waits on a signal (a `TaskCompletionSource`, the fake clock's `Advance`), never a fixed `Task.Delay` that proves something has not happened. `Infrastructure.Tests` drives real git, processes and files and waits through `Eventually`.
- **Listen to the test:** heavy setup, private state or many doubles is a design problem in the production code; raise it rather than reaching in by reflection or a new `InternalsVisibleTo`. Reflection belongs only in `Architecture`.

Preferences:

- **Sociable tests:** real Domain and Application objects; double only the ports. Prefer the hand-written fake in `TestDoubles` (one per port, with `InMemoryState`, `TestSettings` and `FakeTimeProvider`) wherever it is as simple and gives the better test. Use NSubstitute where a fake would be worse: a one-off check of a call, or a wide interface one test touches. Never double a type that is not a boundary.
- **Assertions:** Shouldly for every assertion; xunit's `Assert` only to skip (`Assert.Skip`, `SkipWhen`, `SkipUnless`).
- **Time:** `FakeTimeProvider` and fixed instants, never `DateTime.Now` or `DateTimeOffset.UtcNow`, except an Infrastructure test reading a real process or file time.
- **Naming:** classes are `<Subject>Should`, methods say the behaviour (`RefuseToBuildASlugFromTextWithNoLettersOrDigits`). Fixtures follow CLAUDE.md's: Northwind.* repositories and `C:\Users\me` paths.

After writing or changing tests, run `/review-test-quality` on the files you touched and fix what it reports. Coverage and Stryker (`mutation-testing.md`) show whether written code is exercised; the review's missed cases ask what nobody thought to write.
