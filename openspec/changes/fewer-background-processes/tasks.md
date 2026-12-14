# Tasks

**Implement with:** Opus at high effort; it changes when concurrent reads start and what a scan may reuse, where a mistake shows stale counts rather than failing loudly.

## 1. Times and the gate (application rules)

- [ ] 1.1 `RefreshTimesShould` (or the existing `SourceConventionsShould.KeepRefreshTimesTogether` neighbour): `SessionFolderOutside` is five minutes, documented beside `SessionFolder`.
- [ ] 1.2 `GitReadGateShould`: `WhenQuiet()` completes at once with no hold; with one hold open it completes only when the last of two overlapping holds is disposed; a hold disposed twice counts once.

## 2. The scan keeps unpushed counts with its layout

- [ ] 2.1 `ChangeFilterShould` and the watch-to-stale test (`ConsoleLoadsShould` or `StaleRepositoriesShould`, wherever a counted change marks the repository): a linked worktree's `HEAD` written marks its repository stale as well as rescanning; add the marking if the test is red.
- [ ] 2.2 `WorktreeInspectorShould`: the overload given a known unpushed count runs only `git status` and answers that count (fake `IGit` counts the calls).
- [ ] 2.3 `WorktreeInventoryShould`: a second scan with the layout reused runs no `rev-list --count HEAD` for live worktrees and shows the same unpushed counts; a scan after the repository is marked stale counts them again; a worktree whose head commit differs from the kept key is counted again; F5 (`ScanEveryRepositoryAsync`) counts every one.
- [ ] 2.4 `WorktreeInventoryShould`: a scan holds `GitReadGate` from its first read until it returns, and releases it when a read throws or the scan is cancelled.
- [ ] 2.5 Update `.claude\rules\worktree-scanning.md` (what a scan reads every time) and `docs\verified-facts` only if 2.1 found a gap.

## 3. Pull-request lookups

- [ ] 3.1 `PullRequestCatalogueShould`: with twelve repositories due at once, at most two host listings run together (a fake `IPullRequests` that blocks until released); update the spec scenario's test that pinned four.
- [ ] 3.2 `PullRequestCatalogueShould`: while a `GitReadGate` hold is open no host listing starts, `Find` still answers the kept answer, and the listing starts when the hold ends.
- [ ] 3.3 `PullRequestCatalogueShould`: an `OriginOnly` branch gets no `BranchCreatedAtAsync` call and is answered as with no record (a pull request merged before "creation" is still shown); a `Local` branch is read as today.
- [ ] 3.4 `PullRequestCatalogueShould`: the creation reads and the host listing start together (a fake listing that waits for a signal sees the reflog calls already made), and the stored answer applies the creations (the reused-branch scenarios still pass).
- [ ] 3.5 `SessionRowEnricherShould` and `WorktreeInventoryShould`: rows pass `Local` for worktree, branch and session rows and `OriginOnly` for origin rows; remove any helper this leaves unused.
- [ ] 3.6 Composition: `ConsoleComposition` builds one `GitReadGate` and hands it to `WorktreeInventory` and `PullRequestCatalogue`; the full suite passes (`dotnet test -c Debug --no-build`).

## 4. Session folders outside a repository

- [ ] 4.1 `SessionRowEnricherShould`: a `NotARepository` answer is reused for five minutes (fake clock at 4:59 asks nothing, at 5:01 asks again); a located folder keeps 30 seconds; a failed read is still asked on the next refresh.
- [ ] 4.2 Update `.claude\rules\console-refreshing.md` with the gate and the two lives, and the user guide only if it states either cadence.

## 5. Release

- [ ] 5.1 Raise `Version` to the next free 0.27.0 preview and add the `CHANGELOG.md` line ending with the pull request's number; `dotnet build -c Debug`, `dotnet test -c Debug --no-build` and `dotnet format --verify-no-changes` pass.

## Workflow follow-up

- Owner check: with the Diagnostic log on, start three sessions from the wizard and compare the scan, pull-request refresh and `az` lines after each with the 13 December 2026 log, and one idle ten minutes' counts.
- Archive the change in the pull request that completes it.
