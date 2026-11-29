# Design

## Context

PR L of `upgrade-to-net11` found that Stryker.NET compiles the mutated Core with its own Roslyn (5.9.0 in 5.0.0 and 5.1.0), which does not know C# 15, so Core stayed at `<LangVersion>14</LangVersion>` (the reason in its README; the evidence in `docs\verified-facts\mutation-testing.md`). dotnet-stryker 5.2.0, released 29 November 2026, includes stryker-mutator/stryker-net#4012 (Roslyn 5.9.0 to 5.12.0), which knows C# 15. Since the kept copy of this change (14 November 2026) Core has gained many hierarchies outside Domain and Ports (Application's outcomes, detail steps, launch places, view rows and effects), each with a throwing discard in its switches.

## Decisions

- **Gate first:** confirm with a local changed-code Stryker run on Core (`--since origin/main`, in an ordinary clone, because `--since` tests nothing in a linked worktree) that 5.2.0 compiles C# 15 Core and completes; raise the pin in the same pull request. The `mutation.yml` dispatch is the owner's, after the merge.
- **Language version:** Core drops its own `LangVersion` and inherits the root `Directory.Build.props`'s `latest`, the same as every other project.
- **Order:** raise `LangVersion`, then red (the facts), then each hierarchy `closed` one type per commit, then remove the discard arms, then the `with(...)` check.
- **Every fixed hierarchy is closed, not only Domain's and Ports':** once Core is on C# 15 there is no reason to treat Application's fixed hierarchies differently from the Tui's. `closed` replaces `abstract` (a closed type is implicitly abstract, and CS9384 refuses both).
- **The open hierarchies stay `abstract`:** `Outcome`, `DiagnosticEvent`, `ViewEffect` and `ViewInput` have one top-level case per file and grow a case per feature; `StatusMessage`, `LaunchProblem`, `WizardProblem` and `WizardInput` keep their delegating or fallback arms, which the reflection facts rely on (`effects-and-views.md`). They are named in the widened source convention.
- **Facts follow the code:** `ClosedHierarchiesShould` finds Domain's and Ports' hierarchies by the compiler's `IsClosedTypeAttribute`, fails for an abstract record there that does not carry it, and still requires the cases nested inside their base. `DeclareEveryHierarchyOutsideCoreClosed` becomes `DeclareEveryHierarchyClosedButTheOpenOnes`, over `src` and `tools`, with the open list.
- **Discard arms:** a switch expression that names every case of a closed type loses its throwing discard; one that cannot be exhaustive without it (a `when` clause, a property pattern on a case) keeps it, and so does a switch statement's `default`, which the compiler never checks.
- **Decline rule:** a `with(...)` that IDE0028 does not ask for, or whose target (`IReadOnlySet`, `ConcurrentDictionary`, an indexer initialiser) cannot take it, is declined and recorded.

## Risks

- A Stryker release that reads C# 15 may change mutant counts, and removing discard arms removes their mutants; the runner's next weekly full run is the score that counts (`mutation-testing.md`).
- A case less accessible than its closed base is invisible to another assembly's switch, which then needs a discard (CS8509 says so).
