# Tasks

**Implement with:** Claude Opus 5.5 (`claude-opus-5-5`) at medium effort.

Each fact passes at once, since the code is already right; the scoped Stryker run in section 6 shows it kills its mutant. Each rewrite keeps every fact green. Line numbers are those of run 46305678037.

## 1. Pull requests and accounts

- [x] 1.1 `PullRequestCatalogueShould`: a refresh that starts the repository's lookup of a full listing holding every branch is timed (line 140); one of a fresh full listing that starts nothing is not (line 123); one that starts only two branches' own lookups is (line 134, both mutants).
- [x] 1.2 `PullRequestCatalogueShould`: a branch's own answer is looked up again after exactly fifteen minutes (line 127); its own lookup reads the creation again (line 205); a lookup whose creation read throws answers Failed (lines 208 and 209); a creation git cannot read while the answer is fresh is recorded as none and not read again (lines 238 and 239); a GitHub branch an Azure DevOps listing could not give az is still looked up on its own (line 263).
- [x] 1.3 `PullRequestCatalogue` groups the refresh by the checkout itself, so no `First` is needed (line 77).
- [x] 1.4 `SessionRowEnricherShould`: the login is read again after a minute when one row's organisation is unseen beside a remembered one (line 48).

## 2. Worktrees

- [x] 2.1 `RemoveWorktreeHandlerShould`: a branch Cader did not create is never checked for merging (line 62); then `IsMergedNowAsync` asks only for a branch created here and checked out (lines 62 and 64).
- [x] 2.2 `WorktreeInspectorShould`: a scan's counts end only once both reads have, even when one fails (line 33).
- [x] 2.3 `WorktreeInventoryRepositoriesShould`: a scan whose progress cannot be reported still waits for every read (line 122); a worktree git cannot count keeps its folder (line 509).
- [x] 2.4 `WorktreeInventoryBranchesShould`: a row takes its own branch's tip among several (line 462); one branch git cannot count reads the branches again next scan (line 369); `RepositoryBranches.Unread` is computed (line 381).
- [x] 2.5 `WorktreeInventory` rewrites: every merged read's rows are reported (line 242), the later layout is kept with `MaxBy` (line 402), an unreadable linked path is left out of the disc check (line 399), and only a layout read by this scan is kept, with no separate empty-listing check (line 431). Done; the later layout is kept by `Math.Max` of the two stamps, since `MaxBy` answers a nullable layout.
- [x] 2.6 `StaleRepositories.Stamp` returns the latest mark's number (line 52, both mutants, killed by `StaleRepositoriesShould`). Done the other way round: stamps still count, so no two scans share one, and a mark takes the latest stamp's number, so `MarkedSince` is `>=`.
- [x] 2.7 `PartialWorktreeRowsShould` (new): a listing that returns before any row is read reports nothing (line 42).
- [x] 2.8 `ChangeWatchesShould`: a scan that ends after the watches are disposed starts none (line 46, `live.Clear()` gone).

## 3. Views, launch and key bar

- [x] 3.1 `KeyBarShould`: an item that ends exactly at the width after a cut is kept (line 33); `FittedTo` always builds the bar (line 18).
- [x] 3.2 `ListSelectionShould`: the next wanted row is found after a selection in the middle (lines 84 and 85).
- [x] 3.3 `SessionsViewShould`: sessions in two folders outside any repository form two groups (`SessionsViewState` line 48).
- [x] 3.4 `WizardFitShould`: exactly 80 columns fits (line 32). `WizardViewShould`: moving the list or selecting a choice withdraws a confirmed repository (lines 30 and 31).
- [x] 3.5 `LaunchServiceShould`: a pull launch reports its pulling step (line 82). `LaunchStepsShould`: the refusal names the stage (line 50). `LaunchStep.None` is computed (line 9). `Wording` throws for a fetch with no remote branch (line 311).
- [x] 3.6 `BaseFetches` falls through from its catch (line 70); `DetailRequests` tickets are fresh objects (line 33).

## 4. Settings, install and diagnostics

- [x] 4.1 `InstallKindsShould`: a copy under Program Files outside WinGet's packages is a hand install (line 25).
- [x] 4.2 `UpdateChannelsShould`: an empty marker file is the stable channel (line 28); the catch falls through (lines 28 and 33). Done; the existing empty-marker case covers it once `FakeFolders` reads no lines from an empty file, as `File.ReadLines` does (`FakeFoldersShould`).
- [x] 4.3 `PerformanceCountsShould`: one draw is written in the singular (`DiagnosticLine` line 32).
- [x] 4.4 `TerminalGuiBridge` rewrites (lines 43, 47 and 53). Done with `new StackTrace()`, `Array.Find` and a namespace pattern (a loop is refused by S3267 and S1751).
- [x] 4.5 `ClaudeCodeSupport.Minimum` and `EditorChoice.VsCode` are computed; `EditorChoiceShould`: `Of` refuses Custom (line 33).

## 5. Unused code

- [x] 5.1 Remove `RunningLoads.IsRunning`; `RunningLoadsShould` asks `TryReserve`.

## 6. Check

- [x] 6.1 Stryker on Core from a fresh clone: every listed mutant Killed, and no survivor in the code of #409. Done: a full run scored 99.87 % (3,826 killed, 12 timed out, 5 survived, none without coverage); `ReleaseNotes` line 138 (#409) was simplified and a scoped run scored 100 %; the other four are static mutants in `InheritedEnvironment` and `ProgramLabel` that the runner's run 46305678037 killed.
- [x] 6.2 `dotnet build -c Debug`, `dotnet test -c Debug --no-build` at the solution, `dotnet format --verify-no-changes`, `openspec validate --changes --strict` and the context budget pass.
- [x] 6.3 Version 0.22.0-preview.75 and an Internal CHANGELOG line.
