## Context

See proposal.md, Why. `ConsoleLoads.ScanWorktreesAsync` awaits `LatestSessions.SessionsAsync` (which waits for the first listing) before calling `WorktreeInventory.ScanAsync(sessions)`. The scan lists repositories through an eight-slot `SemaphoreSlim`, merges each repository's results in name order, then `ShownAsync` sets each row's session and awaits `FlaggedAsync` row by row (`CountCommitsAfterAsync`, two `rev-list` runs, outside any slot). `ListedBranchesAsync` awaits each unused branch's `CountCommitsOnNoRemoteAsync` in turn, each in a slot. `InspectedAsync` holds one slot for all of `WorktreeInspector.CountAsync`. `SessionRowEnricher.EnrichAsync` awaits `LocateAsync` per session in turn. (Written before `lighter-git-reads`, which left a worktree two count reads and its last commit from the branch listing.)

## Goals / Non-Goals

**Goals:** the same rows in the same order, with no read waiting on another without need.

**Non-Goals:** fewer reads (wave 1 and `rescan-only-what-changed`); a bigger pool.

## Decisions

### 1. Sessions marked after the scan

`ScanAsync(cancellationToken)` takes no sessions: it reads git and the disc and returns rows with no session. `ConsoleLoads.ScanWorktreesAsync` times that call, then awaits `LatestSessions.SessionsAsync` and marks the rows with the static `WorktreeInventory.WithSessions(rows, sessions)`, the in-memory step `ShownAsync` used to do (a row with no folder of its own takes no session). The scan's refresh time is the git work alone by construction, so `diagnostics`' "the scan waits for the first listing" scenario still holds (the wait is not counted). (An earlier draft passed a task of sessions into `ScanAsync`; that left no exact place to stop the timing without giving the inventory a clock, and marking sessions needs no git.) `SessionsAsync` only waits on the first listing, so calling it after the scan delays nothing, and the rows take the latest listing as the scan returns.

Why this is safe now: the comment that the start-up scan "never competes" with the listing dates from before the pool and wave 1; `claude agents` is one process against git's many, and the measured cost of waiting (the whole listing) is larger than any contention it saves. The PR description reports the start-up scan's time before and after.

### 2. One slot per read

The pool moves out of `WorktreeInventory` into `Application\ReadSlots` (a disposable `SemaphoreSlim` of a given size with `InSlotAsync`, checking the token once the slot is held), one per scan. After `lighter-git-reads` the scan's count is `WorktreeInspector.CountWithoutLastCommitAsync` (status and unpushed count; the last commit comes from the branch listing), so that method gains the overload taking the pool, running its two reads as separate `InSlotAsync` calls started together and awaited with `Task.WhenAll`; `CountAsync` for the detail pane keeps the plain form. Unused branches start all their counts together, each in a slot, and `Task.WhenAll` keeps listing order. `FlaggedAsync` runs for every row at once, its `CountCommitsAfterAsync` (two dependent `rev-list` runs) in one slot, and `ShownAsync` keeps the rows' order through `Task.WhenAll`. `Task.WhenAll` also observes every failure, so none is left unobserved. The slot is still held only around one read, so no read waits on another for a slot.

### 3. Enrichment through its own pool of eight

`EnrichAsync` starts `LocateAsync` for every distinct folder through a `ReadSlots` of eight and builds the rows in listing order once all have answered; the 30-second location cache and the folder-gone check are unchanged. A folder holds its slot for both its runs (`rev-parse`, then `branch --show-current`), so at most eight folders are located at once. Distinct folders, so two sessions in one folder share one read.

## Risks / Trade-offs

- [An order-dependent bug: a parallel merge changes which orphan rows appear] → the merge step itself is unchanged (it runs after every repository's reads, in name order); `WorktreeInventoryLeftoversShould` keeps its orphan facts and gains one with reads that finish in reverse order.
- [Cancellation leaves reads running] → `InSlotAsync` already checks the token once the slot is held; a fact cancels mid-scan and asserts no read starts afterwards.
- [Eight more git processes at once during start-up while `claude agents` runs] → measured in the PR; the pool is unchanged.
