**Implement with:** Opus 5.5 at high effort: about a hundred hierarchies change modifier and their switches lose an arm, so each removal must be checked against the compiler's exhaustiveness and the open hierarchies the reflection facts rely on, and the Stryker gate needs reading.

## 1. Gate

- [ ] 1.1 Confirm dotnet-stryker 5.2.0 bundles a Roslyn that reads C# 15 (stryker-mutator/stryker-net#4012), and pin it in `.config\dotnet-tools.json`.
- [ ] 1.2 Run Stryker on Core changed since `origin/main` in an ordinary clone; it compiles C# 15 and completes. Leave the `mutation.yml` dispatch to the owner after the merge.

## 2. Core on C# 15

- [ ] 2.1 Raise Core's `LangVersion` to `latest` (drop its own setting) and remove the reason from its README. Verify the build and the Core tests pass.
- [ ] 2.2 Red: turn `ClosedHierarchiesShould` to the `IsClosedTypeAttribute` marker and widen `DeclareEveryHierarchyOutsideCoreClosed` to `DeclareEveryHierarchyClosedButTheOpenOnes`, both failing for Core's hierarchies.
- [ ] 2.3 Green: mark each fixed Core hierarchy `closed`, one type per commit.
- [ ] 2.4 Remove the throwing discard arms over Core's closed types (Core, Infrastructure, Tui, `LaunchParts`). Verify there is no CS8509 and `KeepNoThrowingDiscardInASwitchOverAClosedType` passes.
- [ ] 2.5 Turn every comparer-taking `HashSet` and `Dictionary` (sorted and concurrent kinds too) under `src` and `tools` into a collection expression with `with(...)` where the target takes one, `ChildCommandWords`, `ChildCommand` and `PullRequestCatalogue` included; record each declined site in the design; keep IDE0028 and IDE0300 to IDE0306 at `warning`. A refactor commit, the full test run green before and after.
- [ ] 2.6 Set IDE0410 (labelled `break` and `continue`) at `warning` in `.editorconfig` and fix what it flags. A refactor commit, the full test run green before and after.

## 3. Docs and release

- [ ] 3.1 Update `CLAUDE.md`, `values-and-null.md`, `mutation-testing.md`, `docs\verified-facts\mutation-testing.md`, `.editorconfig`'s IDE0028 comment and `SourceConventionsShould`'s comments, within the context budget.
- [ ] 3.2 Check for outdated and vulnerable packages and update anything new.
- [ ] 3.3 Raise `Version` to 0.22.0-preview.73 with a CHANGELOG line under Internal.
