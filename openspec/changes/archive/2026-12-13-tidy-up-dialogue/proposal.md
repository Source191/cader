# Proposal

## Why

Finished worktrees, branches and sessions pile up faster than anyone clears them, and each has to be cleared on its own row: `d` and a dialog per branch whose upstream has gone (the owner's Worktrees tab listed 26 of them), a trip to the Sessions tab to delete a stopped session before its worktree can go, and sessions whose folder has gone left in the list. Most of these hold nothing that could be lost, but finding that out row by row costs time and buries the rows that need a decision.

## What Changes

- **`T` Tidy up, on the Sessions and Worktrees tabs,** opens one dialog listing everything that looks finished: worktrees and branches whose pull request merged or closed or whose upstream is gone, leftover folders, and sessions whose folder has gone, grouped under Worktrees, Branches, Leftover folders and Sessions.
- **Each line has a tick box and says why:**
  - **Ticked:** nothing on it can be lost, whoever created it.
  - **Unticked but tickable:** something minor goes with it, named on the line: a stopped session in the worktree (deleted with it; Claude Code keeps its conversation), ignored files outside build output, or work finished less than a day ago.
  - **Shown but not tickable:** anything that needs force (changes, commits at risk, a leftover holding files) or can never be removed (a lock, a running session), with the reason and, where force applies, that `D` on its row forces it.
- **Space ticks or unticks, Enter removes every ticked line, Esc closes without change.** The dialog is the confirmation, so nothing more is asked. A worktree's stopped sessions are deleted before it, and its branch goes with it. The status line counts what went and names anything kept.
- **One judgement of "nothing can be lost",** in the domain, read again as each line is removed; the next change, `auto-tidy-worktrees`, reuses it to tidy up without asking.
- **`T Tidy up` is on the Worktrees tab's key bar,** and in both tabs' help; the Sessions bar has no room for it at 120 columns.

## Capabilities

### New Capabilities

- `worktree-tidying`: what looks finished, what can be lost by removing it, and the dialog that removes what the user ticks.

### Modified Capabilities

- `worktree-management`: the Worktrees key bar gains T Tidy up.

## Impact

- **Implement with:** Opus at high effort; a new dialog reducer and a removal that deletes sessions before their worktrees, with every line judged again as it goes.
- **Code:** `Domain` (the tidy-up verdict, its minor losses and blocks), `Application\TidyUpLines` (which rows are lines, built off the UI thread), `Application\LatestWorktrees` (the latest scan's rows, published by `ConsoleLoads`), `TidyUpView` with its state, input and effect, `OpenTidyUp` and `TidyUp` effects, `TidyUpHandler` and `TidyUpOutcome`, `Tui\TidyUpDialog`, `DialogEffects`, `Wording`, both key lists, the Worktrees bar.
- **Release:** `Version` to the next free 0.27.0 preview and a `CHANGELOG.md` line; the user guide gains a Tidying up section.
- **Out of scope:** tidying up without asking (`auto-tidy-worktrees`, the next change); forcing anything from the dialog (force stays a typed confirmation per row); changing `R`; deleting anything on origin; multiple Claude accounts.
