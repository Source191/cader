# Design

## Context

See proposal.md for why. `SourceConventionsShould` already reads every source file under `src` as text for rules the analysers cannot hold (`KeepRefreshTimesTogether`, `UseNoNullForgivingOperator`).

## Goals / Non-Goals

**Goals:**
- Each member has one summary, and a test keeps it so.

**Non-Goals:**
- Reviewing what the remaining comments say.

## Decisions

1. **A text rule, not an analyser.** `SourceConventionsShould.GiveEachMemberOneSummary` fails for two `/// <summary>` openings with no declaration line between them, naming the file and line. The C# compiler does not warn for a doubled summary, and an analyser package for one rule is more than it is worth. *Alternative:* enabling `GenerateDocumentationFile` with CS1570-style checks; they validate XML shape, not duplicates.

2. **The folder by hand.** The pull request's description carries the one-off step `Remove-Item "$env:LOCALAPPDATA\Cader\launch-drafts" -Recurse` for the owner, not `MAINTAINING.md` (a one-off step belongs in its pull request).

## Risks / Trade-offs

- [The text rule misreads a summary inside a string or a commented-out block] → it reads only lines whose trimmed text starts with `///`, which only doc comments do.
