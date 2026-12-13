# Design

## Context

See proposal.md for why. What the code does today:

- **Removal rules** live in `Domain\RemovalDecision` and are carried out by `Application\Actions\WorktreeRemover`, the only holder of `IFolderDeleter`. `RemoveWorktreeHandler` re-reads a leftover's files from the disc before deciding.
- **The scan's facts on a row:** `DirtyFiles` (git status, untracked included), `UnpushedCommits` (commits on no remote branch; for a branch row already zero when the merged pull request's head holds them all), `CommitsAfterMerge`, `Flag` (`Gone`, `Closed`, `LeftBehind`, `NoPullRequest`), `PullRequest` (with its `Finished` time), `LastCommitAt`, `LeftoverFileCount`, and `Session` (running sessions only, from `WithSessions`).
- **Session deletion** (`DeleteSessionHandler`) removes the job (`IClaudeCli.RemoveAsync`), forgets its description and closes its tab (`SessionTabs.CloseAsync`, which waits for the shell), then removes a Cader-created worktree.
- **Dialogs that need work first** build it off the UI thread with `IEffectContext.RunInBackground` and open on its answer (`DialogEffects.ReportProblem`); dialogs with rules are reducers bound to their controls (`console-dialogs.md`).
- **Only the Worktrees tab holds the scan's rows,** and only `LatestSessions` holds the listing, so the Sessions tab has no door to the worktrees yet.

## Goals / Non-Goals

**Goals:**
- One pure verdict, in the domain, of what removing a line would lose; `auto-tidy-worktrees` reuses it.
- Every removal goes through `RemoveWorktreeHandler`, `WorktreeRemover` or git, re-reading as it acts; nothing new deletes a folder.
- The dialog's state is a pure reducer; the Tui only draws and binds.

**Non-Goals:**
- Forcing from the dialog: `D` and its typed name stay the only way to force.
- Respecting the tab's filter: the dialog reviews everything finished.
- Colour in the dialog's lines: a plain list, as the solution chooser uses, drawn in one tone.

## Decisions

### 1. A domain verdict with named losses and blocks

`Domain\TidyVerdicts.Of(TidyFacts facts, DateTimeOffset now)` answers a closed `TidyVerdict`: `Ready`, `Minor(IReadOnlyList<MinorLoss>)` or `Blocked(TidyBlock)`.

- `TidyFacts`: the line's kind (`TidyKind`: Worktree, Branch, Leftover, Session), changed files, commits at risk, leftover files (and whether the count hit its limit), locked, the running session's name or none, the stopped sessions' names, ignored files outside build output, and the last change.
- `MinorLoss` (closed): `StoppedSessions(names)`, `IgnoredFiles(count)`, `FinishedRecently`.
- `TidyBlock` (closed), each with `NeedsForce`: `Changes(n)`, `CommitsAtRisk(n)`, `LeftoverFiles(n, AtLeast)` need force; `Locked` and `RunningSession(name)` never.
- Blocks are checked first, in the order `RemovalDecision` refuses (running session, lock, then work), so the line gives the reason the remove key would.

**Commits at risk** are the row's `UnpushedCommits`, or zero when its pull request merged with a recorded head and `CommitsAfterMerge` is zero (`BranchFlags.TryMergedHead`). That is what lets a squash-merged worktree whose upstream has gone start ticked, matching what branch rows already do.

**Finished recently** is the later of the pull request's `Finished` time (when recorded) and the last commit, within `TidyRules.FinishedFor` (24 hours) of now; neither known is not recent. **Build output** is `TidyRules.BuildOutput = ["bin", "obj", ".vs", "TestResults"]`, matched against any segment of an ignored file's path, ignoring case.

*Alternative:* extend `RemovalDecision`. Rejected: it answers "may the user remove this when asked", with force; the tidy-up asks "what would go", and the next change adds "may Cader remove it unasked", a third policy that should not share one switch.

### 2. Which rows are lines

`Application\TidyUpLines.Listed(row)` takes:
- health Orphan, Broken or Empty as a leftover;
- health Ok or Locked on a branch as a worktree, and health Branch as a branch, when the flag is `Gone`, `Closed` or `LeftBehind`, or the pull request merged;
- a background session with no process whose folder no longer exists as a session.

Never Origin or Elsewhere. Each line carries its target (`TidyTarget`, closed: the row, or the session) so the handler acts on what was shown.

### 3. Built off the UI thread from the latest scan and listing

`T` on either tab raises `OpenTidyUp`, an `IDialogEffect`. `DialogEffects` runs `TidyUpLines.BuildAsync` with `RunInBackground`:

- **Inputs:** the latest rows from `Application\LatestWorktrees` and the sessions from `LatestSessions`. `LatestWorktrees` holds a closed `WorktreeScan` (`NotScannedYet` or `Scanned(rows)`), which `ConsoleLoads.ScanWorktreesAsync` replaces after each scan.
- **Ignored files:** read only for a worktree that would otherwise be `Ready` or `Minor` (`IGit.ListIgnoredFilesAsync` on the worktree), so a blocked worktree costs nothing more.
- **Answers:** `NotScannedYet`, nothing to tidy up, or the lines, which the dialog opens on.

*Alternative:* route `T` through `ConsoleView` as Enter on a worktree consults the Sessions rows. Rejected: the dialog needs facts no row holds (ignored files, stopped sessions in a folder), so a snapshot and an off-thread build is simpler than passing rows between tabs.

### 4. The dialog reducer

`Application\Views\TidyUpView.Reduce(TidyUpState, TidyUpInput)`:

- **State:** `TidyUpState(Lines, Ticked, Selected)`, starting with every `Ready` line ticked and the first item selected.
- **Lines:** `TidyLine` is closed: `Heading(TidyGroup)` and `Item(Key, Group, Name, Repository, Verdict, Target)`.
- **Inputs:** `Up`, `Down`, `PageUp(rows)`, `PageDown(rows)`, `Toggle`, `Confirm`, `Cancel`. The selection only lands on items.
- **Effects:** `Toggle` changes nothing on a `Blocked` item. `Confirm` answers `TidyUpEffect.Remove(items)` in the order shown, or `NothingTicked`; `Cancel` answers `Close`.

### 5. The Tui dialog

`Tui\TidyUpDialog` holds a `ListView` over the lines as text from `Wording.TidyUpLine`: `[x]`, `[ ]` or a blank for a blocked line, then the name, repository and reason, with headings in capitals. A `KeyDown` handler on the list turns Up, Down, PageUp, PageDown, Space, Enter and Esc into `TidyUpInput`s before the list's own bindings. The binder then pushes the state back (the rows' text and `SelectedItem`) under a `binding` guard, as `WizardControls` does.

Its size is the screen less two cells each side and one row above and below (116 x 34 at 120 x 36), with a one-row hint above the list: Space ticks, Enter tidies up, Esc cancels.

*Alternative:* a custom `IListDataSource` with tones. Rejected for now: its drawing in 2.6.0 is unverified, and a plain list is already proven by the solution chooser.

### 6. Carrying out the choice

`TidyUp(IReadOnlyList<TidyLine.Item>)` is dispatched to `TidyUpHandler` (an `IEffectHandler<TidyUp>`), which goes through the lines in order:

- **Leftover:** `RemoveWorktreeHandler.RemoveAsync(row, forced: false)`, which re-reads the folder and applies `RemovalDecision`.
- **Worktree:**
  1. Reads the latest listing again, and keeps the worktree when a session now runs in it.
  2. Deletes each stopped session in it as `DeleteSessionHandler` does (job, description, tab), without that handler's worktree step.
  3. Removes the worktree through `WorktreeRemover.CarryOutAsync` with `RemovalDecision.RemoveWorktree(Forced: false)`. Not forced, so git still refuses changes or a lock that appeared meanwhile.
  4. When the remover keeps the branch to ask about it (a hand-made branch, or a squash merge git does not count as merged), deletes it with force: the verdict already found no commit at risk.
- **Branch:** `IGit.DeleteBranchAsync(force: true)`; branch rows are checked out nowhere, so nothing can commit to them meanwhile.
- **Session:** removes the job and forgets its description; its folder has gone, so there is no tab to wait for.

`TidyUpOutcome(Worktrees, Branches, Folders, Sessions, Kept)` carries the kept lines with a closed `KeptBecause` (a `RemovalReason`, a running session, a folder in use, or git or Claude Code refusing). A failure is logged as `Failed(FailureSite.TidyUp, …)` with an `ExceptionSummary`, never a path or a name, and the line is counted as kept.

*Alternative:* call `DeleteSessionHandler.DeleteAsync` as it is. Rejected: it would remove the worktree under the manual rules and ask about the branch, which the dialog has already settled.

## Risks / Trade-offs

- **[Ticking many lines removes them with one key]** → Only ticked lines go, each line shows its reason first, nothing needing force can be ticked, and each line is judged again as it goes.
- **[Reading ignored files slows the dialog on many worktrees]** → Read only for worktrees that could go; the working spinner shows meanwhile.
- **[The latest scan is up to one refresh old]** → The handler re-reads what matters (leftover files, sessions, git's own refusal of changes and locks).
- **[Deleting a stopped session removes it from the Sessions tab]** → The line says so before it is ticked, and Claude Code keeps the conversation.
- **[T is not on the Sessions bar]** → It is in the Sessions help and works there; the bar's first row would not fit 120 columns with every conditional key shown.
