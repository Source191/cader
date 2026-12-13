# Proposal

## Why

Automatic tidying up (`auto-tidy-worktrees`) removes only what Cader created and what has been finished for a day. Everything else still has to be cleared one row at a time: branches made by hand or whose record Cader forgot before that change (the owner's 26 gone branches among them), worktrees holding a local `.env`, worktrees with a stopped session in them, sessions whose folder has gone. Each needs `d` and a dialog on its own row, and a worktree with a stopped session needs a trip to the Sessions tab first.

## What Changes

- **`T` Tidy up, on the Sessions and Worktrees tabs,** opens one dialog listing everything that looks finished: worktrees and branches whose pull request merged or closed or whose upstream is gone, leftover folders, and sessions whose folder has gone. The rows are grouped under headings (Worktrees, Branches, Leftover folders, Sessions).
- **Each line has a tick box and says why:**
  - **Ticked:** nothing on it can be lost.
  - **Unticked but tickable:** something minor goes with it: a stopped session in the worktree (deleted with it; its transcript stays), ignored files outside build output, or a merge less than a day old.
  - **Shown but not tickable:** anything that needs force (changes, commits at risk, a leftover holding files) or can never be removed (a lock, a running session, outside the roots), with the reason and, where force applies, that `D` on its row forces it.
- **Space ticks or unticks, Enter or the Tidy up button removes every ticked line, Esc closes without change.** The dialog is the confirmation, so nothing more is asked; the status line then counts what went, as automatic tidying up does.
- **The judgement is the auto-tidy one,** with the user's tick standing in for Cader's ownership and the day's wait, and it is read again as each line is removed. Hand-made branches are offered too, since the user is the one choosing.
- **`T Tidy up` is on the key bar** only while the latest scan found something to list, and in the help always. With nothing to list, `T` says so in the status line.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `worktree-tidying`: the tidy-up dialog, its groups, ticks and reasons, and the key that opens it from both tabs. This change is stacked on `auto-tidy-worktrees`, which creates the capability; archive that one first.

## Impact

- **Implement with:** Opus at high effort; a new dialog reducer, a Terminal.Gui list with tick boxes and headings that must fit 120 x 36, and a removal that deletes sessions before their worktrees.
- **Code:** `Domain\TidyDecision` (a chosen mode and the tickable reasons), a `TidyUpView` reducer over `TidyUpState`, `Tui\TidyUpDialog` and its controls, `OpenTidyUp` (a dialog effect from both tabs), a latest-worktrees snapshot beside `LatestSessions`, `TidyUpHandler` (chosen lines, sessions first, through `DeleteSessionHandler`'s path), `Wording`, `WordingOfOutcomes`, both key lists.
- **Release:** `Version` to the next free 0.27.0 preview and a `CHANGELOG.md` line; the user guide's Tidying up section gains the dialog.
- **Out of scope:** forcing anything from the dialog (force stays a typed confirmation per row); changing `R` (it resumes without a dialog, and resuming can be undone); deleting anything on origin; multiple Claude accounts.
