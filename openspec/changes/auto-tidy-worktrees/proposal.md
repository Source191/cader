# Proposal

## Why

Worktrees and branches pile up faster than anyone clears them: the owner's Worktrees tab listed 26 local branches whose upstream was gone, each needing `d` and a dialog to delete. Most of them hold nothing that could be lost: their work is inside a merged pull request. Clearing them by hand costs time and attention, and leaving them buries the rows that need a decision.

There is also a gap behind the pile: when Cader removes a worktree it created and keeps the branch (git does not count a squash merge as merged, so it asks, and the answer is often Keep), it forgets that it created the branch. From then on nothing can treat that branch as Cader's own.

## What Changes

- **A Tidy up automatically setting** (`tidyUpAutomatically` in `config.json`, a Tidy up automatically row on the Config tab, Enter turns it on or off and saves at once, `r` resets it). **Off by default**, for new installs and upgrades alike: nothing is removed without asking until the user turns it on.
- **While it is on, Cader tidies up after a Worktrees scan,** removing only what holds nothing to lose and has been finished for a while:
  - a branch checked out nowhere that Cader created, merged (inside its merged pull request's head, or merged into origin's default branch) with no commit on no remote branch;
  - a worktree Cader created that is clean, has no unpushed commits, no lock, no session of any kind in it, no ignored files outside build output, and whose branch is merged as above; its branch goes with it;
  - a leftover folder (orphan, broken or empty) holding no files;
  - a branch or worktree only once 24 hours have passed since the later of its pull request's merge and its last commit.
- **Never:** a branch or worktree Cader did not create, anything on origin, anything outside the roots, a leftover folder holding a file, a locked worktree, or one with a session. Anything that does not qualify stays for the user, as now.
- **Reported:** the status line says what was tidied up (for example "Tidied up 2 worktrees and 4 branches"); a removal that fails is left for the next scan and recorded in the diagnostic log, never shown as an error.
- **Cader remembers a branch it created after removing its worktree,** while the branch exists, so the branch row that a kept branch leaves is still Cader's own to tidy up. Branches whose record was forgotten before this change are not remembered; the tidy-up dialog (`tidy-up-dialogue`, already shipped) clears those.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `worktree-tidying`: Cader also tidies up on its own, reusing the dialog's judgement of what can be lost. This change is stacked on `tidy-up-dialogue`, which creates the capability; archive that one first.

- `settings`: the Tidy up automatically setting kept in `config.json`, off by default.
- `config-tab`: the Tidy up automatically row, toggled by Enter, with its tooltip.
- `worktree-management`: the record of a created branch outlives its worktree, so branch deletion's ownership rule still applies to the branch row it leaves.

## Impact

- **Implement with:** Opus at high effort; it is the first action Cader takes on the user's work without asking, so every rule needs a test that it refuses, and the judgement is re-read from git and the disc as it acts.
- **Code:** `Domain` (merge evidence and the automatic rule on top of `TidyVerdicts`), `Domain\Settings`, `Ports\UserConfig`, `ICreatedWorktrees` and `Infrastructure\State\JsonFileStore` (remembering created branches), `WorktreeRemover` (keeps the record when the branch stays), `ConsoleLoads` (gathers candidates after a scan), `WorktreesView` (raises the effect), `TidyUpHandler`'s automatic mode, the Config rows, view, wording and toggle handler, `DiagnosticEvent` counts.
- **Release:** `Version` to the next preview of 0.27.0 and a `CHANGELOG.md` line; the user guide's Worktrees and Config sections.
- **Out of scope:** stopped sessions, which only the dialog removes; recovering branch records forgotten before this change; deleting a squash-merged branch without asking on `d` (manual removal keeps today's question); anything on origin; multiple Claude accounts.
