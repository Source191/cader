# Design

## Decisions

- **New outcome cases, not a flag:** `StartSessionOutcome.StartedWithoutATab` and `RenameSessionOutcome.RenamedWithoutItsTab`, each a notice, so every switch over the outcomes names them.
- **`OpenTabHandler` still throws** a refused tab's `TerminalException` after forgetting its pending registration, so `R` keeps stopping at the first refused tab; only the start and the rename, whose real work is done by then, catch it. `OpenTabHandlerShould.LeaveThePendingRegistrationWhenTheTerminalRefusesTheTab` pinned the old behaviour and becomes `ForgetThePendingRegistrationWhenTheTerminalRefusesTheTab`.
- **No reason in the words:** the refusal's text is an exception message, which never reaches the screen (`wording.md`); the words say what to do instead.
- **`UpdateCheck` publishes what it found before writing the record,** and a refused or held record (`IOException`, `UnauthorizedAccessException`) is not a failed check. `ScreenLoopShould`'s failed-check tests used an unwritable record; they now use one that cannot be read.
- **A silent resume** says `claude --bg --resume exited with code N`, as `ClaudeCli.RefusalWords` already does for the other subcommands.

## Risks

None beyond the rows' own.
