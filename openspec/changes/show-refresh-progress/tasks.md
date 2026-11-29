# Tasks

**Implement with:** Opus 5.5 at high effort: partial results from one scan must fit the existing ordering rules ("a scan's rows never replace those of a later scan", the selection kept across a refresh, the filter, the orphan merge in name order), and the refresh mark touches the console's layout code, which has known Terminal.Gui pitfalls (`terminal-gui.md`).

Each task is red, green, refactor, with a commit per step.

## 1. Scan progress

- [x] 1.1 `WorktreeInventoryRepositoriesShould.ReportTheRowsOfEachPrefixReadInNameOrder` and `ReportNoRowsWhileTheFirstRepositoryIsUnread`, with `HeldRuns` releasing repositories out of order; `ScanProgress` (rows, read, to read) through `ScanAsync`'s and `ScanEveryRepositoryAsync`'s `IProgress<ScanProgress>`. Commit.
- [x] 1.2 `WorktreeInventoryRepositoriesShould.ReportNothingWhenOneRepositoryIsReadAgain` (a rescan reading one marked repository reports nothing; one reading every repository reports). Commit. (Passed on arrival, as 1.1's green step already reports only for more than one layout read again; committed as "Pin down".)
- [x] 1.3 `WorktreeInventoryLeftoversShould.LeaveWorktreeRootLeftoversToTheFinalRows`: a prefix holds no broken worktree, no empty folder under the worktree root and no empty leftover under a root. Commit. (Passed on arrival, as 1.1's green step merges only repositories into a prefix; committed as "Pin down".)
- [x] 1.4 `ConsoleLoadsShould.ReportNoRowsBeforeTheSessionsArrive` (the first sessions listing held while two repositories are read: the counts arrive with no rows until it returns, then both repositories' rows at once, marked with its sessions); `PartialWorktreeRows`. Commit.

## 2. Reducer and wording

- [x] 2.1 `WorktreesViewShould.ShowPartialRowsOnlyWhileUnloaded`, `KeepTheSelectionFromPartialToFinalRows` and `IgnorePartialRowsOnceLoaded`; `WorktreeRowsPartial`, `ScanCount` and `ListSelection.LoadSoFar`. Commit.
- [x] 2.2 `WordingOfScreensShould.CountTheRepositoriesRead` (the waiting words and the title's progress) and `WordingShould.MarkARefreshDim` (`Wording.CountsLine`). Commit.

## 3. Screen

- [x] 3.1 `LoadSequenceShould.AcceptAPartialInputOnlyForTheNewestTicket` and `DropAPartialInputAfterItsFinal`; `TableBody` hands a progress that posts partial inputs with the load's ticket, and the waiting indicator words the state's count. Commit.
- [x] 3.2 `ConsoleScreen.FrameChanged` draws `Wording.CountsLine` with the shown tab's `Loading` (its loads in flight), and a load's start and end redraw the frame. Verify with the headless smoke check (`dotnet run -- smoke <exe> <worktree-folder>` from `tools\HeadlessTerminal`, exit 0) and a capture of the first scan filling from the top in a scratch build. Commit. (The smoke check and the capture are left to the owner: the implementing agent never runs Cader, and the smoke check stops at step 33 on its machine. That ↻ measures one column was read in a throwaway Terminal.Gui 2.6.0 program, `docs\verified-facts\terminal-gui.md`.)

## 4. Release

- [x] 4.1 `.claude\rules\console-screen.md`, Layout, and `.claude\rules\console-refreshing.md`; `docs\user-guide.md`, where it describes the waiting words. Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` one preview step above the previous step of the implementation plan and add a CHANGELOG `Unreleased` entry under Changed (the first scan fills the Worktrees tab from the top; a ↻ marks a refresh in progress). Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate show-refresh-progress`. Commit.

## Workflow follow-up

- Archive the change in the pull request that completes it.
