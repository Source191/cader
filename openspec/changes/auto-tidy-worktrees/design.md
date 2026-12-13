# Design

## Context

See proposal.md for why. What the code does today:

- **Removal rules** live in `Domain\RemovalDecision` (refuse, remove through git, delete a leftover folder) and are carried out by `Application\Actions\WorktreeRemover`, the only holder of `IFolderDeleter`, which deletes only strictly inside the roots and waits about five seconds for a held folder.
- **Ownership** is `ICreatedWorktrees` (`JsonFileStore`'s created folder), one `CreatedWorktree(Path, Branch, Repository, CreatedAt)` per worktree the wizard made. `WorktreeRemover` calls `ForgetCreatedWorktreeAsync` as soon as git has removed the worktree, before it decides the branch, so a kept branch loses its owner.
- **Merged** for a removed worktree is git's `IsMergedAsync` into the remote default branch, which a squash merge never satisfies. The scan has a better answer for rows with a branch: `BranchFlags.TryMergedHead` and `CommitsAfterMerge`, and for branch rows `UnpushedCommits` is already zeroed when the merged head contains every commit. Worktree rows are not zeroed.
- **The scan** (`WorktreeInventory.ScanAsync`) ends with a fire-and-forget `OriginPruner`; `ConsoleLoads.ScanWorktreesAsync` then adds the sessions of the Sessions tab's latest listing (`WithSessions` marks only live ones). A load's input goes through `TableBody.Apply` whether or not the tab is shown, and any effect the reducer returns is dispatched.
- **Settings** are one immutable `Domain\Settings`, saved through `SettingsFile` and toggled from Config rows by a handler per setting (`ToggleTabProfileHandler` is the latest).

## Goals / Non-Goals

**Goals:**
- Reuse the dialog's verdict, adding only ownership and merge, so the two never disagree about what can be lost.
- Every removal re-reads its facts as it acts and goes through `WorktreeRemover` or git, never around them.
- A tidy-up is a tracked effect, so quitting mid-removal asks first, as for any running action.

**Non-Goals:**
- Changing what `d`, `D` or a session's delete do, beyond keeping the branch record.
- Reading activity inside a folder (file times); the 24-hour wait uses the merge and the last commit.
- Recovering branch records already forgotten.

## Decisions

### 1. The dialog's verdict, plus ownership and merge

`tidy-up-dialogue` ships `Domain\TidyVerdicts` (`Ready`, `Minor` or `Blocked`), `TidyRules` (the day and the build output) and `TidyUpLines`. Automatic tidying up takes a line only when its verdict is `Ready` (so no stopped session, no ignored file outside build output, nothing finished within the day, nothing at risk), it is a leftover or Cader created it, and, for a worktree or branch, it is merged. `Domain\AutoTidy.Takes(TidyVerdict, bool createdHere, MergeEvidence)` is that rule, tested on its own.

*Alternative:* a separate automatic rule set. Rejected: "nothing can be lost" must mean one thing in the dialog and without it.

**Merged evidence** is a closed `MergeEvidence`: `InsideMergedHead` (the row's pull request merged with a recorded head and `CommitsAfterMerge` is zero), `MergedIntoDefault` (git's merged check, asked by the handler only when the first is missing), or `NotMerged`. A last change that cannot be read is not recent to the verdict, so the automatic rule also requires the last commit to be known.
### 2. Cheap candidates in the load, the expensive facts in the handler

`ConsoleLoads.ScanWorktreesAsync`, only while `settings.Value.TidyUpAutomatically` is on, reads the created records and picks the rows that pass every check the scan already answers (health, created here, no session in the listing, flags, counts, the wait). It attaches them to `WorktreeRowsLoaded` as `TidyPlan.Due(rows)` or `TidyPlan.None`. Nothing extra runs when the setting is off.

`WorktreesView` returns `AutoTidyUp(rows)` for a `Due` plan. Its handler builds each row's line again with `TidyUpLines` (the latest listing, the ignored files and, only when needed, git's merged check), keeps any row `AutoTidy.Takes` now refuses, and removes the rest through the dialog's `TidyUpHandler` steps, which already re-read a leftover from the disc and let git refuse changes or a lock.

A row the handler keeps for a reason only it reads (ignored files, git's merged check) would otherwise be read again after every scan, every 15 seconds. `Application\TidyMemory`, one per console, remembers each such row's key and leaves it out of the plan until `RefreshTimes.TidyKeptAgain` (10 minutes) has passed.

*Alternative:* do it all in the load. Rejected: a removal can wait five seconds for a held folder, and a scan is timed and awaited by the tab; a load that deletes is also invisible to the quit question.

*Alternative:* a fire-and-forget like `OriginPruner`. Rejected for the same quit reason: `RunningEffects` and `TableBody.RunInBackground` are what make q ask while something is running.

### 3. One tidy-up at a time, refused quietly

`AutoTidyUp` overrides equality so every `AutoTidyUp` is equal: `RunningEffects` then refuses one while another runs. Its refusal must not show `StatusMessage.StillRunning`, since the user did nothing: `AutoTidyUp` carries a new marker, `IQuietWhenRefused`, which `TableBody.RunInBackground` honours, with a line in `EffectRoutingShould`.

### 4. Acting through the existing doors

- A worktree goes through `WorktreeRemover.CarryOutAsync` with `RemovalDecision.RemoveWorktree(Forced: false)` and `createdHere: true`. Not forced, so git itself still refuses a worktree with changes that appeared in the last instant. When the remover answers `BranchKept` (git's merged check failed on a squash merge), the handler deletes the branch with force, which its own `InsideMergedHead` evidence justifies, and forgets the branch record.
- A branch goes through `IGit.DeleteBranchAsync(force: true)`, then its record is forgotten.
- A leftover goes through `WorktreeRemover.CarryOutAsync` with `RemovalDecision.DeleteFolder(Forced: false, Prune: health is Broken)`, so the inside-the-roots guard and the in-use handling are the remover's as now.

### 5. Remembering created branches

`ICreatedWorktrees` gains `ReadCreatedBranchesAsync`, `RememberCreatedBranchAsync(CreatedBranch)` and `ForgetCreatedBranchAsync(FolderPath repository, BranchName branch)`, with `CreatedBranch(Repository, Branch, CreatedAt)` kept in its own folder beside the created worktrees. `WorktreeRemover` remembers the branch when its outcome keeps the branch (`BranchKept`, `RemovedBranchNotDeleted`), and every branch deletion (`DeleteBranchHandler`, the remover's own delete, the tidy-up) forgets it. A branch row counts as created here when a `CreatedBranch` or a `CreatedWorktree` names its repository and branch; the second catches a worktree removed outside Cader, whose record was never forgotten.

*Alternative:* stop forgetting the `CreatedWorktree` record. Rejected: its key is the folder path, which a later worktree can reuse, and the detail pane's Created line reads it by path.

### 6. The setting

`Settings.TidyUpAutomatically`, `TidyUpWhenUnset = false`, `UserConfig.TidyUpAutomatically` as `tidyUpAutomatically`, a `ConfigRow.TidyUpAutomatically(bool On)` after Worktrees refresh, `ResetTarget.TidyUp`, and `ToggleTidyUpHandler` returning `ToggleTidyUpOutcome`, copying the PowerShell profile row's path end to end. No start-up decision: a missing property is off for everyone.

### 7. Reporting

It answers the dialog's `TidyUpOutcome`, whose sentence already counts what went; a row kept by the automatic rule is not counted as kept, and an outcome that removed nothing maps to `StatusMessage.None`. Each failure is logged as a `DiagnosticEvent` with `FailureSite.TidyUp`, the decision's case as a `CodeName` and an `ExceptionSummary`, never a path or branch name.

## Risks / Trade-offs

- **[A tab or editor still sits in a worktree a day after its merge]** → Cader's tab records name no folder, so it cannot tell. The 24-hour wait makes it unlikely; if it happens, git empties the folder, the remover waits, and the empty folder is listed and tidied up later, as for `d` today.
- **[Pull request facts are cached or missing]** → A row whose lookup has not landed has no `InsideMergedHead`; it falls back to git's merged check or keeps. Nothing is removed on a guess.
- **[Turning it on removes a lot at once]** → Only rows Cader created; the status line says how many; the setting's tooltip says what it does before the user turns it on.
- **[An ignored file that matters lives under bin or obj]** → Accepted: those folders are rebuilt by every build.
- **[The user presses d on a row the tidy-up is removing]** → Both go through the remover and git; the second fails as it would for any row already gone, and the tidy-up logs it as a failure.

## Migration Plan

None: the setting is off for every existing install, and the branch records start from this version.
