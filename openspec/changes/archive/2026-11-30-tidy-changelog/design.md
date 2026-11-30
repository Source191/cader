# Design

## Context

See proposal.md, Why. The baseline is 0.21.1. Each number was checked against GitHub on 30 November 2026, and each suspected fix of something unreleased against the code at tag `v0.21.1`.

## Goals / Non-Goals

**Goals:** a reader of 0.22.0 meets each change once. **Non-Goals:** losing any behaviour change a 0.21.1 user would notice.

## Decisions

### Numbers to add or correct

| Entry (its first words) | Pull requests |
| --- | --- |
| Install, upgrade and uninstall | #399 (not the proposal #397), and steps 1 and 2 |
| w on the Sessions tab | #393 |
| A session started from the new-session wizard | #406 |
| The console opens without waiting | #405 |
| The detail pane fills faster | #403 |
| You can see a refresh at work | #402 |
| The Worktrees tab rescans in a fraction | #401 |
| The worktrees appear sooner | #400 |
| Cader now looks up pull requests once a minute | #395 |
| The diagnostic log now says what froze the screen | #394 |
| The Sessions tab now lists sessions every 30 seconds | #392 |
| Cader now runs fewer git commands | #391 |
| A session no longer shows as outside its repository | #398 (not the proposal #396) |
| A session being started no longer waits | #383 |
| The new-session wizard now fits | #382 |
| Removing a merged worktree | #381 (#379 is an issue) |
| Saving a setting no longer crashes | #364, with issue #358 |
| A stray space typed along with n | #345, with issue #339 |
| A branch name reused | #384 |
| The licence notices | #389, #384 |
| Origin pruner (Internal) | #372, with issue #368 |
| Help keys two to a line (Internal) | #319, with issue #315 |
| Core moves to C# 15 (Internal) | #408, with issue #299 |
| A native build for Arm | #253, with issue #93 |
| A Cader profile deleted in Windows Terminal | #275, #294, with issue #218 |

Step 9 of the previous stack's pull requests that changed the tool and are named nowhere join the entry they belong to: #354 (accounts, Internal), #355 (#351's entry).

### Entries removed, their numbers moved

- **#325** (left behind after a rebase): the BRANCH column is new, so it joins that entry.
- **#294** (setup-terminal changes the settings file more carefully): 0.21.1 never wrote that file, so it joins #275's.
- **#409's first half** (notes between previews): joins the install entry. Its second half, a fresh tab after an update, stays: 0.21.1 reopened in the update tab.
- **#309** (Internal, the first part of tracking branches): joins the branches entry.
- **#279's note that Core stays on C# 14, and the mutation fixes of code new since 0.21.1 (#372, #340):** superseded, joined to Internal's C# 15 and mutation entries.
- **#389** (licence notices): removed only if `git show v0.21.1:THIRD-PARTY-NOTICES.txt` named the versions 0.21.1 shipped, which the table in that change's archive says; otherwise kept.

### Clauses cut

- **#392:** the login read every minute (accounts are new). **#406:** the launch counts one step fewer (the count is new). **#384:** the `· no PR` flag (new); the old pull request no longer shown stays. **#383:** the Diagnostic log toggle as the example (new); Check for updates stays.
- **#346:** "every 30 seconds until you change it" stays there and #392 becomes part of the same entry.

### Entries merged

| Becomes one entry | From |
| --- | --- |
| Worktrees scan much faster | #308, #391, #400, #401 |
| Refresh at work | #402 (stays alone) |
| Branches without a worktree, BRANCH, pruning | #309, #312, #313, #325, #365 |
| Refresh intervals, 30 seconds, refresh on change, F5 | #346, #347, #392 |
| Fetch before branching and its setting | #270, #273 |
| The diagnostic log: setting, rows, clear, opening, contents, `CADER_LOG` gone | #254, #274, #298, #303, #304, #330, #394 |
| Launching: faster, named steps, early fetch | #366, #406 |
| Tabs keep their names and are found | #326, #331 |
| .NET 11 (Changed) | #280 |
| .NET 11 and C# 15 (Internal) | #277, #278, #279, #408 |
| Mutation testing (Internal) | #282 to #286, #296, #305, #319, #340, #354, #372, #410 |

### The check

It reads the entries of the sections the pull request changes, so old releases pass. Dependabot's line (`Add-InternalChangelogEntry.ps1`) already carries its number. A pull request cannot know its number before it is opened, so the author adds it after opening, as today.

## Risks / Trade-offs

- [The 0.22.0 date is the merge's, not the writing's] → set it as the last commit before the owner merges.
- [A merged entry hides a detail] → the pull requests it names hold the detail.
