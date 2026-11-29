## Why

Cader's Core project is the one project still held at C# 14, because Stryker.NET 5.0.0 and 5.1.0 compiled the mutated Core with Roslyn 5.9.0, which reads C# 15 syntax as an error and stops the whole `mutation.yml` run (#299). As a result Core's type hierarchies are plain `abstract` records, and every switch over one ends in a discard arm that throws `UnreachableException`: a new case compiles and fails only at run time, while the rest of the code base (Infrastructure, Tui, the tool project, the tests and tools) has the compiler check it. dotnet-stryker 5.2.0 (29 November 2026) bundles Roslyn 5.12.0 (stryker-mutator/stryker-net#4012), so the gate is open.

## What Changes

- Raise the `dotnet-stryker` pin from 5.1.0 to 5.2.0.
- Raise Core's `LangVersion` from 14 to the solution's `latest` (C# 15), and drop the reason from its README.
- Mark every Core hierarchy whose cases are fixed `closed`: Domain's and Ports', and Application's too (the `Outcome` families, effects, results, rows, screens' states), keeping the hierarchies that grow a case per feature open (`Outcome`, `DiagnosticEvent`, `ViewEffect`, `ViewInput`, `StatusMessage`, `LaunchProblem`, `WizardProblem`, `WizardInput`).
- Turn `ClosedHierarchiesShould` to the compiler's `IsClosedTypeAttribute` marker, and widen `SourceConventionsShould.DeclareEveryHierarchyOutsideCoreClosed` to the whole of `src` and `tools`, naming the open hierarchies.
- Drop the throwing discard arms of switch expressions over Core's closed types, in Core, Infrastructure and the Tui (`LaunchParts` has only a switch statement, which keeps its `default`).
- Turn every `HashSet`, `Dictionary` (and their sorted and concurrent kinds) built with a comparer under `src` and `tools` into a collection expression with `with(...)` wherever the target type takes one, `ChildCommandWords`, `ChildCommand` and `PullRequestCatalogue` included, and keep IDE0028 and IDE0300 to IDE0306 at `warning` so a new one is asked for.
- Hold IDE0410 (a labelled `break` or `continue` instead of a Boolean loop flag or a `goto`) at `warning`, fixing anything it flags.
- Update the rules and docs that say Core is held at C# 14.
- No change a user can see.

## Impact

- **Gate:** checked by a local changed-code Stryker run on Core with 5.2.0; the `mutation.yml` dispatch is left to the owner after the merge.
- **Code:** `src\Source191.Cader.Core` and the switches over its types elsewhere; `.config\dotnet-tools.json`; `ClosedHierarchiesShould` and `SourceConventionsShould`.
- **Implement with:** Opus 5.5 at high effort: about a hundred hierarchies change modifier and their switches lose an arm, each checked against the compiler and the open hierarchies.
- **Docs:** `CLAUDE.md`, `.claude\rules\values-and-null.md`, `mutation-testing.md`, `checks.md` where it applies, `docs\verified-facts\mutation-testing.md` and Core's README.
