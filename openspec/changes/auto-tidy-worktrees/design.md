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
- One pure judgement, in the domain, of whether a row may be tidied up and, if not, why; `tidy-up-dialogue` reuses its reasons.
- Every removal re-reads its facts as it acts and goes through `WorktreeRemover` or git, never around them.
- A tidy-up is a tracked effect, so quitting mid-removal asks first, as for any running action.

**Non-Goals:**
- Changing what `d`, `D` or a session's delete do, beyond keeping the branch record.
- Reading activity inside a folder (file times); the 24-hour wait uses the merge and the last commit.
- Recovering branch records already forgotten.

## Decisions

### 1. A domain judgement with named reasons

`Domain\TidyDecision.For(TidyFacts facts, DateTimeOffset now)` returns a closed `TidyDecision`: `RemoveWorktree`, `DeleteBranch`, `DeleteFolder(Prune)`, or `Keep(TidyReason)`. `TidyReason` is a closed record with a case per rule (`NotCreatedHere`, `NotMerged`, `CommitsAtRisk(int)`, `Changes(int)`, `Locked`, `Session(ListedName)`, `IgnoredFiles(int)`, `FinishedRecently(DateTimeOffset due)`, `LeftoverFiles(int)`, `OnOrigin`, `OutsideTheRoots`, `NotKnownYet`). `TidyFacts` carries the row's facts plus what only the action can settle: created here, any session in the folder, ignored files outside build output, merged evidence, last change.

*Alternative:* extend `RemovalDecision`. Rejected: it answers "may the user remove this when asked", which allows hand-made worktrees and unmerged ones; mixing in "may Cader remove it unasked" would put two policies behind one switch.

**Merged evidence** is a closed `MergeEvidence`: `InsideMergedHead` (the row's pull request merged with a recorded head and `CommitsAfterMerge` is zero), `MergedIntoDefault` (git's merged check, asked only when the first is missing), or `NotMerged`/`NotKnown`. With `InsideMergedHead`, commits on no remote are safe, which is what lets a squash-merged worktree whose upstream is gone qualify.

**Last change** is the later of the pull request's `Finished` (when `RecordedTime.At`) and the row's `LastCommit.Made`; neither known is `NotKnownYet` and keeps. `TidyRules.FinishedFor = TimeSpan.FromHours(24)` sits beside the judgement, as a threshold rather than a cadence (`RefreshTimes`'s own rule).

**Build output** is `TidyRules.BuildOutput = ["bin", "obj", ".vs", "TestResults"]`, matched against any path segment with `OrdinalIgnoreCase`; any other ignored file keeps the worktree.

### 2. Cheap candidates in the load, the expensive facts in the handler

`ConsoleLoads.ScanWorktreesAsync`, only while `settings.Value.TidyUpAutomatically` is on, reads the created records and picks the rows that pass every check the scan already answers (health, created here, no session in the listing, flags, counts, the wait). It attaches them to `WorktreeRowsLoaded` as `TidyPlan.Due(rows)` or `TidyPlan.None`. Nothing extra runs when the setting is off.

`WorktreesView` returns `TidyUp(rows)` for a `Due` plan. `TidyUpHandler` then, for each row: re-reads a leftover's files from the disc (`LeftoverFiles`), a worktree's changed files, the latest session listing, the ignored files (`IGit.ListIgnoredFilesAsync` on the worktree) and, only when needed, git's merged check; builds `TidyFacts`; and acts only on a non-`Keep` decision.

A row the handler keeps for a reason only it reads (ignored files, git's merged check) would otherwise be read again after every scan, every 15 seconds. `Application\TidyMemory`, one per console, remembers each such row's key and leaves it out of the plan until `RefreshTimes.TidyKeptAgain` (10 minutes) has passed.

*Alternative:* do it all in the load. Rejected: a removal can wait five seconds for a held folder, and a scan is timed and awaited by the tab; a load that deletes is also invisible to the quit question.

*Alternative:* a fire-and-forget like `OriginPruner`. Rejected for the same quit reason: `RunningEffects` and `TableBody.RunInBackground` are what make q ask while something is running.

### 3. One tidy-up at a time, refused quietly

`TidyUp` overrides equality so every `TidyUp` is equal: `RunningEffects` then refuses one while another runs. Its refusal must not show `StatusMessage.StillRunning`, since the user did nothing: `TidyUp` carries a new marker, `IQuietWhenRefused`, which `TableBody.RunInBackground` honours, with a line in `EffectRoutingShould`.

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

`TidyUpOutcome(int Worktrees, int Branches, int Folders, int Failed)`; `WordingOfOutcomes` says what was tidied up, leaving out a count of none, as a success; an outcome that removed nothing maps to `StatusMessage.None`. Each failure is logged as a `DiagnosticEvent` with `FailureSite.TidyUp`, the decision's case as a `CodeName` and an `ExceptionSummary`, never a path or branch name.

## Risks / Trade-offs

- **[A tab or editor still sits in a worktree a day after its merge]** → Cader's tab records name no folder, so it cannot tell. The 24-hour wait makes it unlikely; if it happens, git empties the folder, the remover waits, and the empty folder is listed and tidied up later, as for `d` today.
- **[Pull request facts are cached or missing]** → A row whose lookup has not landed has no `InsideMergedHead`; it falls back to git's merged check or keeps (`NotKnownYet`). Nothing is removed on a guess.
- **[Turning it on removes a lot at once]** → Only rows Cader created; the status line says how many; the setting's tooltip says what it does before the user turns it on.
- **[An ignored file that matters lives under bin or obj]** → Accepted: those folders are rebuilt by every build.
- **[The user presses d on a row the tidy-up is removing]** → Both go through the remover and git; the second fails as it would for any row already gone, and the tidy-up logs it as a failure.

## Migration Plan

None: the setting is off for every existing install, and the branch records start from this version.
