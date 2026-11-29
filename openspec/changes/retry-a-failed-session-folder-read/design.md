## Context

After `lighter-git-reads` (#391), `SessionRowEnricher.AskGitAsync` asks `IGit.LocateAsync` (one `git rev-parse --path-format=absolute --show-toplevel --git-common-dir`) and then `CurrentBranchAsync`, and `LocateAsync` stores whatever comes back in `locations` for `CacheWindow` (30 seconds). `IGit.LocateAsync` answers `GitLocation?`: null both when git says the folder is outside a repository and when git fails for any other reason, so the enricher cannot tell them apart and keeps both as `SessionLocation.Outside`.

A timeout is not one of these: `ProcessRunner` throws `ProcessTimedOutException`, which leaves `EnrichAsync`, fails the sessions load (`LoadFailed`, the banner) and stores nothing. The failures that reach the cache today are a git run that ends non-zero for another reason (a crash, a repository git refuses to read) and a folder removed between `folders.DirectoryExists` and git starting (`GitCli` answers exit -1 for it).

## Goals / Non-Goals

**Goals:** a failed read is never kept; a real "outside a repository" and every successful answer are kept as today.

**Non-Goals:** the timeout path, the cache window, the worktrees scan.

## Decisions

### 1. A closed answer from `IGit.LocateAsync`

`LocateAsync` answers a closed record, `GitLocationRead` with `Located(GitLocation Location)`, `NotARepository` and `Failed` (`values-and-null.md`, closed hierarchies). `GitCli` answers `NotARepository` for exit 128 whose standard error holds "not a git repository" (`StringComparison.Ordinal`), as its other English matches do; Git for Windows ships no translations (`locale.md`). Exit 0 with two readable lines is `Located`; anything else, exit -1 for a vanished folder included, is `Failed`. #391 has no other caller of `LocateAsync`, so the change stays inside the port, the adapter and the enricher.

Alternative considered: keep `GitLocation?` and ask a second question only when it is null; rejected because it costs a git run in exactly the case that is already slow or failing.

### 2. Return a failed answer, never store it

On `Failed`, `LocateAsync` returns the folder's last good answer when one is held, past its window or not (decision 3), and otherwise `SessionLocation.Outside` with `Head.Unknown`, as today, for this refresh only; it stores an answer only when it is not from a failed read, so the next refresh asks git again; `NotARepository` and `Located` are stored as today. The branch query (`CurrentBranchAsync`) is unchanged: its null already means a detached or unknown head, which is a real answer.

### 3. The last good answer stands in for a failed one

The cache entry outlives its window for this purpose: an entry past the window is asked again, but it is kept until a read succeeds, so a failed read can return it. Only a folder with no earlier answer falls back to `Outside`.

### 4. Overlap with the open stack

`SessionRowEnricher` is changed by #391 (`AskGitAsync`) and #392 (`fewer-background-polls`, the account refresh in `EnrichAsync`), and `IGit` and `GitCli` by #391. This change touches only `LocateAsync`, `AskGitAsync`, `IGit.LocateAsync`, `GitLocation` and `GitCli.LocateAsync`, so it builds after both merge with no other conflict.

## Risks / Trade-offs

- [A folder whose git read keeps failing is asked every refresh] → one `rev-parse` per refresh for that folder, the cost before caching; such a folder is rare and its failure is real.
- [The last good answer can be stale, for a folder whose branch changed while git failed] → it is replaced by the next read that succeeds; stale but right beats fresh but wrong.
- [A failed read of a folder never read before still shows the row outside its repository for one refresh] → accepted; there is nothing better to show.

## Decisions

- **The last good answer on a failure (owner, 29 November 2026):** when an earlier answer for the folder is held, past its window or not, a failed read shows that answer instead of `Outside`, for that refresh only, and is not stored; task 1.4.
