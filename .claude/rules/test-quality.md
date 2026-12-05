---
paths:
  - "test/**/*.cs"
---

# Test quality

A test earns its place by failing when behaviour breaks; a weak one gives false confidence and is copied by the next change. Every test should:

- **Assert something:** Sonar's S2699 fails the build on a test with no assertion.
- **Assert behaviour, not presence:** not `ShouldNotBeNull`, `Should.NotThrow`, a non-blank or substring check (`ShouldContain("5")`) or `ShouldBeOfType` alone; assert the whole outcome record, the effects returned, the state left. Where swallowing a failure is the behaviour, also assert what it left.
- **Test decisions, not wiring:** branches, parsing, validation, ranking, transitions; not a constructor argument or constant read back, `ToString` returning `Value`, record equality or `Composition`'s wiring. Pin a literal; never compute the expected value with the function the code calls (`Palette.ForState`).
- **Never test the test double:** never fake the class under test or assert what a fake was told to answer. A fake answers as its port does, checked by `TestDoubles\*Should`.
- **Match its name:** the body checks what the name says and arranges its condition (one folder cannot show "any folder"), in the class it names.
- **Be one Theory, not copies:** `[InlineData]` or `TheoryData`, not facts copied to change a value or a `foreach` of cases; delete an exact duplicate. Facts whose names state different rules stay apart.
- **Be able to fail:** with the behaviour removed it goes red; an empty list, or a harness that never delivers the key, checks nothing.
- **Cover the edges:** each limit's minimum, maximum, one below and one above; empty and blank text; null only from outside (`values-and-null.md`).
- **Cover the unhappy paths:** invalid input, a failing program or file, cancellation, a repeat, two refreshes at once, and the families where the first full review found its possible bugs (`/review-test-quality`, section 3): every failure a port throws, done then a last step fails, unreadable is not missing, untidy outside data, facts gone stale, people's text.
- **Be deterministic and independent:** no shared state or order. `Core.Tests` waits on a signal (`TaskCompletionSource`, `FakeTimeProvider.Advance`), never a fixed `Task.Delay` proving something has not happened, and gives every collaborator the fake clock, never `TimeProvider.System`. `Infrastructure.Tests` drives real git, processes and files and waits through `Eventually`.
- **Listen to the test:** heavy setup, private state or many doubles is a design problem; raise it, never reach in by reflection or `InternalsVisibleTo`. Reflection belongs in `Architecture`.

Preferences:

- **Sociable tests:** real Domain and Application objects; double only the ports, with the hand-written fake in `TestDoubles` (and `InMemoryState`, `TestSettings`, `FakeTimeProvider`) wherever it is as simple. NSubstitute where a fake would be worse: a one-off call check, or a wide interface one test touches. Never double a type that is not a boundary.
- **Assertions:** Shouldly; xunit's `Assert` only to skip (`Assert.Skip`, `SkipWhen`, `SkipUnless`).
- **Time:** `FakeTimeProvider` and fixed instants, never `DateTime.Now` or `UtcNow`, but for an Infrastructure test reading a real process or file time.
- **Naming:** `<Subject>Should` classes, behaviour methods (`RefuseToBuildASlugFromTextWithNoLettersOrDigits`); Northwind.* repositories and `C:\Users\me` paths.

After writing or changing tests, run `/review-test-quality` on them and fix what it reports. Coverage and Stryker (`mutation-testing.md`) show whether code runs; the review's missed cases ask what nobody thought to write.
