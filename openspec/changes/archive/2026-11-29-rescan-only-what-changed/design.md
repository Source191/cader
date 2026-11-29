## Context

See proposal.md, Why. After `lighter-git-reads`, `pull-requests-per-repository`, `retry-a-failed-session-folder-read` and `parallel-scan-reads`, `WorktreeInventory.ScanAsync(token)` reads git alone (`ConsoleLoads` marks the sessions afterwards with `WorktreeInventory.WithSessions`) and runs every git read in one of eight `ReadSlots`. It classifies each root's children on disc, then per repository reads `worktree list`, then together each live worktree's `status` and `rev-list` and the branch listing (`for-each-ref`, with the email `GitCli` caches), `symbolic-ref` when there are unused or origin-only branches and `rev-list` per unused branch; then it merges in name order, adds orphans and leftovers, sets pull requests from `PullRequestCatalogue` and counts commits after a merged pull request's head. `ChangeWatches` keeps one watch per planned folder (a repository's `.git` with subfolders) and calls the tab's `RefreshSchedule.Changed()` for each change `ChangeFilter` counts.

## Goals / Non-Goals

**Goals:** a scan costs about two git runs per live worktree plus a full read of only the repositories that changed; rows identical to a full scan's.

**Non-Goals:** fewer reads per live worktree; watching working folders.

## Decisions

### 1. Two tiers: a repository's layout and everything else

A repository's layout is what the scan reads from git per repository: the worktree entries, the branch listing with tips and upstreams, origin's default branch, each unused branch's commits on no remote, and (decision 4) its merged pull requests' counts. It is kept in a per-repository cache inside `WorktreeInventory`, with the scan's stamp and start time and, for each linked worktree, whether its folder and `.git` file existed. A live worktree's counts (changed files, unpushed commits), a detached head's last commit, and everything read from the disc (folders, orphans under `.claude\worktrees`, leftovers, file counts) are read on every scan, and the merge, orphan and leftover rules run over the cached and fresh layouts exactly as before, so a scan's rows are what a full scan gives. Orphans were going to be part of the layout; they stay a disc read because it is cheap and a folder Claude Code makes under `.claude\worktrees` writes nothing in the git folder.

### 2. What makes a layout stale

A repository's layout is read again when any of these holds, else it is taken from the cache:

| Cause | Comes from |
| --- | --- |
| No entry yet, or the entry is five minutes old | the scan's clock |
| Its git folder recorded a worktree record or `HEAD` change (as before, also starting a scan) | `ChangeWatches` |
| Its git folder recorded a layout change: anything under `refs`, `packed-refs`, `FETCH_HEAD`, `config` (a branch's upstream, a deleted branch's section), or a worktree's `locked` or `gitdir` (no scan starts) | `ChangeWatches` |
| A repository's watch overflowed | `ChangeWatches`, every repository |
| F5, or the reload after an action | the console, every repository |
| A linked worktree's folder or `.git` file came or went on disc since the read (git then lists it as prunable, and nothing in the git folder changes) | the scan, from the disc |
| Any part of the read failed (an empty worktree listing, a failed branch listing or branch count) | never kept, so the next scan reads it again |

`config` and the worktree files were added to what the proposal listed: an upstream set with `git branch --set-upstream-to` writes only `config`, and `git worktree lock` writes only `worktrees\<name>\locked`, so without them a row's upstream or lock would stay stale for up to five minutes. Lock files (`*.lock`) and `packed-refs.new` are left out, since git renames each to its real name, which is marked.

**Marks are numbered, never taken.** `Application\StaleRepositories` hands a scan a stamp before it reads anything and numbers each mark (one repository, or every repository) after every stamp taken before it; a layout is stale when its repository was marked after its stamp. The proposal had the scan take and clear a stale set as it starts; that is wrong once two scans overlap (decision 3): the earlier scan would take marks the later one needed, and a scan that cleared a mark could still keep a layout it read before the change. With numbered marks nothing is cleared, a change heard during a scan stays for the next one, and every scan judges each layout against every mark since its own read began. Everything sits behind one `System.Threading.Lock`, since marks arrive on the watchers' pool threads.

Reference changes mark only, because they follow git's everyday work, Cader's own origin prune included, and starting a scan for them would make every scan start the next (`ChangeFilter`'s existing reason). A Root watch's change names no repository and marks none: a new clone has no layout yet, and a folder deleted from a root is caught by the disc check above.

Why five minutes: a safety net for a change a watch never reports (a network drive, a folder Windows refused to watch, recorded as `WatchTrouble`) costing one full scan in twenty at the default interval. Alternative considered: no safety net; rejected because a missed event would then leave a row wrong until the user presses F5.

### 3. Overlapping scans

One reserved scan runs at a time (`RunningLoads`), but the reload after an action runs through `Track` without reserving, so it can overlap a timed scan: the cache has two writers. A scan keeps each repository's layout as it is read, and replaces a kept layout only when its own scan began later (`ConcurrentDictionary.AddOrUpdate` comparing stamps), so an earlier scan that ends last never puts back what it read before the action. The reload passes `LoadScope.Everything`, which marks every repository before its scan starts (`WorktreeInventory.ScanEveryRepositoryAsync`), so it reads everything again and any layout the earlier scan keeps is already stale for the scan after. A repository gone from the roots drops its layout, so one cloned again in its place is read afresh.

F5 while a scan runs still starts nothing (the existing rule), so it reads every repository only when it can start a scan.

### 4. Merged counts kept with the layout

The count of commits after a merged pull request's head is kept in the repository's layout, keyed by the revision (`refs/heads/<branch>` or `refs/remotes/origin/<branch>`) and the head commit, and goes with the layout. The proposal keyed it by the branch's tip (`%(objectname)` added to `GitBranchListing`) and head, kept across layouts; that misses a move of origin's default branch, which the count reads too (`rev-list --cherry-pick` against `origin/HEAD` leaves out work already there), so a fetch could leave the count wrong. Every move of a tip or of origin's default branch is a reference change that marks the layout stale, so a count kept with the layout is right for as long as the layout is, and no tip is needed: `GitBranchListing` is unchanged. A new pull request head is a new key. Scans that share a layout add to its counts at once (a `ConcurrentDictionary`), and a count git could not make is not kept.

## Risks / Trade-offs

- [A change that git records somewhere this design does not watch leaves a row stale] → the five-minute safety net and F5; `GitCliIntegrationShould.MarkTheRepositoryForEveryCommandARowDependsOn` runs every git command Cader's rows depend on (worktree add, remove and prune, switch, commit, fetch, branch create and delete, an upstream set, worktree lock and unlock, rebase, pack-refs, origin's prune) against real git through a real `FolderChanges` watch, and `LeaveTheRepositoryUnmarkedByTheScansOwnReads` checks the scan's own reads mark nothing, or every scan would read everything again.
- [More memory for the cache] → one layout per repository found, a few kilobytes each, dropped with its repository, and one number per repository ever marked.
- [A rename of `.git\packed-refs` during `git pack-refs` arrives as a delete and a create] → both mark stale only.

## Migration Plan

None: the cache starts empty, so the first scan after an update is a full one.
