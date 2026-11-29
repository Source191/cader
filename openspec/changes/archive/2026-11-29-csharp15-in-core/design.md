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
- **Discard arms:** a switch expression that names every case of a closed type loses its throwing discard (87 arms: 71 in Core, 13 in Infrastructure, 3 in the Tui). A switch over a tuple keeps it, because its discard stands for pairs the code never builds (`WorktreeRemover`'s branch step, `WorktreesView`'s two branch-row switches; CS8509 names one when it goes), and `KeepNoThrowingDiscardInASwitchOverAClosedType` skips tuple switches. A switch statement's `default` stays too, as the compiler never checks one; `LaunchParts`' is such a statement.
- **A discard that was a real answer:** `SettingsScope.For` threw `ArgumentException` for the rows with no dialog; it now names those five cases, so a new `ConfigRow` fails the build there instead of reaching the throw.
- **Collection expression arguments where the target takes them:** a site whose target type is constructible by a collection expression becomes `[with(comparer), ...]`; a site whose target cannot take one is left alone. IDE0028 is already at `warning` and asks for exactly the constructible ones (checked in a scratch project on SDK 11.0.100, 29 November 2026), so a new one is caught.
- **Every site today is declined,** because none has a target that takes a collection expression (checked against the compiler, 29 November 2026):
  - **`ChildCommandWords`** (seven sets): the fields are `IReadOnlySet<string>`, which is not constructible (CS9174). Declaring them `HashSet<string>` would publish a mutable set, and a helper building the set would move the Accepted static-initialiser mutants (`mutation-testing.md`, Marks).
  - **`ChildCommand.Programs`, `GitCli.NoPrompts` and `GitCli`'s environment copy:** a `Dictionary` has no single-argument `Add`, so a collection expression of `KeyValuePair`s is refused (CS9215), an `IReadOnlyDictionary` target is not constructible (CS9174), and C# 15 has no dictionary expression (`["git": ...]` does not parse).
  - **`PullRequestCatalogue`'s four caches:** `ConcurrentDictionary`, the same CS9215.
- **IDE0410 at `warning`:** labelled `break` and `continue` are C# 15; the rule (checked to fire on a `goto` out of nested loops) flags nothing in `src` or `tools` today.

## Risks

- A Stryker release that reads C# 15 may change mutant counts, and removing discard arms removes their mutants; the runner's next weekly full run is the score that counts (`mutation-testing.md`).
- A case less accessible than its closed base is invisible to another assembly's switch, which then needs a discard (CS8509 says so).
