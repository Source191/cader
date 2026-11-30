---
paths:
  - "**/LatestSessions*.cs"
  - "**/RunningLoads*.cs"
  - "**/ReadSlots*.cs"
  - "**/ScanProgress*.cs"
  - "**/ScanCount*.cs"
  - "**/PartialWorktreeRows*.cs"
  - "**/ChangeWatches*.cs"
  - "**/ChangeFilter*.cs"
  - "**/StaleRepositories*.cs"
  - "**/LoadScope*.cs"
  - "**/ConsoleLoads*.cs"
  - "**/WorktreeInventory*.cs"
  - "**/OriginPruner*.cs"
---

# Scanning worktrees

How the worktrees are scanned and what is read again. The timers and the folder watches are in `console-refreshing.md`.

## A scan

- **The first scan** runs once as the console opens, whichever tab is shown, and reads git at once; `ConsoleLoads` times `WorktreeInventory.ScanAsync` (git alone, no sessions), then waits for the Sessions tab's first listing (succeeded or failed) through `Application\LatestSessions` only to mark sessions (`WorktreeInventory.WithSessions`). `LatestSessions` holds the latest listing for every scan, so a scan runs no `claude agents` of its own.
- **After it** the Worktrees tab rescans on every show, on F5, at the Worktrees refresh interval while shown (never on its timer while hidden) and for a change a folder watch heard, shown or not.
- **One at a time:** `Application\RunningLoads` lets one scan run; the console reserves one on the UI thread before `TriggerLoad` and starts nothing when it cannot, and the scan function is wrapped in its `Track`, so the reload after an action is counted but never skipped.
- **Inside a scan** every git read takes one of eight slots (`Application\ReadSlots`, one pool per scan, held only around one read, checked for cancellation once held): a worktree's status and unpushed count run as separate reads, a repository's unused branches are counted together and every row's merged-pull-request count runs at once. Each repository's results merge in name order and each list keeps its order (`Task.WhenAll`), so rows and orphans are what a serial scan gives. Session enrichment locates each distinct folder through its own pool of eight.
- **Progress:** a scan that reads more than one layout again reports a `ScanProgress` as each repository's reads return: how many, in any order, and the rows of the longest prefix in name order (empty and broken leftovers and the worktree root's folders come only in the final rows). `PartialWorktreeRows` hands the tab the count at once and the rows once the first listing has returned, marked by `WithSessions`.
- **Reads per scan:** every git run carries `GIT_OPTIONAL_LOCKS=0` (`GitCli`), so `status` never rewrites a worktree's index; a repository's `user.email` is read at most every ten minutes inside `GitCli`; a worktree on a listed branch takes its last commit from that branch's tip time (`log -1` only for a detached, unknown or unlisted head); a session folder costs one `rev-parse` (`IGit.LocateAsync`) and one `branch --show-current`.
- **Pruning:** a scan that shows a ○ origin row starts `Application\OriginPruner` for that repository, never awaited: `git remote prune origin` with the fetch's no-prompt settings, at most once an hour per repository from the attempt, a failure recorded once and never shown. Its reference changes only mark the repository stale (`ChangeFilter`).

## Rescanning only what changed

- **Two tiers:** a repository's layout (its worktree listing, what the disc held for each linked worktree, its branches with origin's default and the unused branches' counts, and its merged pull requests' counts by revision and head) is kept in `WorktreeInventory` between scans; each live worktree's status and unpushed count, the orphans, leftovers and every disc fact are read every scan, so the rows are a full scan's.
- **Stale when:** no layout yet; five minutes since its read (the safety net); `Application\StaleRepositories` marked the repository after its read began; a linked worktree's folder or `.git` file came or went since; or its read failed anywhere (never kept). A repository gone from the roots drops its layout.
- **Marks:** `ChangeWatches` marks a git folder's repository for every change `ChangeFilter` answers `StaleOnly` (refs, `packed-refs`, `FETCH_HEAD`, `config`, a worktree's `locked` or `gitdir`) or `Rescan`; a repository watch's overflow marks every repository. F5 and the reload after an action pass `LoadScope.Everything`, which marks every repository before the scan (`ScanEveryRepositoryAsync`).
- **Overlapping scans:** a scan takes a stamp before reading; a mark is numbered after every earlier stamp and never taken away, so a change heard during a scan stays for the next, and a layout replaces a kept one only when its scan began later.
