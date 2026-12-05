# Design

## Context

Step 1 of `openspec\implementation-plan.md`: seven possible bugs from the 5 December 2026 test quality review, each where removing a worktree decides wrongly whether work is deleted. Each row is confirmed with a red test before its fix; a row whose test passes is dropped as not a bug.

## Decisions

- **Delete lists the sessions afresh.** `DeleteSessionHandler` asks `IClaudeCli.ListSessionsAsync` after `claude rm`, only when a Cader-created worktree is about to be judged, and marks the row's session with `WorktreeInventory.WithSessions`, so "live" means what the worktrees view means: an interactive session, or a background one with a running process, working in the folder or under it. The deleted session is left out by its session id in case the listing still holds it. `LatestSessions` was rejected: it can be minutes old, and the newest session is the one most likely to be in the folder. A listing that fails (`ClaudeCliException`, or output that is not the listing) keeps the worktree with a new `RemovalReason.SessionsNotListed`, worded without the exception's message.
- **A `.claude\worktrees` folder with a live pointer is judged last.** A repository's orphans were judged against the registrations of the repositories read so far, so a worktree of a later repository read as an orphan, and so did one of a repository outside the roots. A folder there whose `.git` file points at a gitdir that exists is now set aside and judged once every repository is merged: listed by then, it is that repository's row and nothing more; owned by a repository the scan read but not listed, it is a copy of a worktree folder and stays an orphan (`GitPointer.TargetExists`); owned by any other repository, it is elsewhere (`GitPointer.RegisteredElsewhere`), as the same folder directly under a root already is. Such rows come with the final rows, after the progress reports, like the worktree root's folders.
- **Lock before folder.** `WorktreeHealth` reads a registered worktree's lock before its folder and its `.git` file: git never prunes a locked registration, so neither does Cader.
- **A failed prune after a deletion is the deletion.** `WorktreeRemover` answers `DeletedFolder` when `PruneWorktreesAsync` throws `GitException` after the folder went, as the deletion happened and the stale registration shows as a broken row for the next prune. No new outcome: the user's next look at the worktrees tab shows what is left.
- **The force dialog's answer is judged against the list.** `WorktreesView.Force` looks the confirmed row up by key in the current list and judges `RemovalDecision.For(row.Facts(), forced: true)` again; a refusal says why without offering force. A row the list no longer holds is judged as it was confirmed, as the remover reads the disc and git again anyway.
- **Cloud placeholders stay unverified.** Telling a cloud placeholder folder from a link needs `LinkTarget` (null for a placeholder), but no test can make a placeholder without a registered sync provider, so the plan's rule applies: no code change, and the owner is asked to try force-removing a worktree whose folder holds a OneDrive placeholder folder.

## Risks

- **One more `claude agents` run per session delete** in a Cader-created worktree: about a second, after the tab is closed and before git is asked anything. The delete is already a slow, rare action.
- **A copy versus a live checkout spelt differently:** a worktree its own repository lists under another spelling (an 8.3 short name) would read as a copy and an orphan, as it did before this change.
