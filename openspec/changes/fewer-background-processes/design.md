# Design

## Context

See proposal.md for why. The parts this change touches:

- **`PullRequestCatalogue`** starts a repository's lookup from `RefreshStaleAsync`, which both `SessionRowEnricher.EnrichAsync` and `WorktreeInventory.ScanAsync` call without awaiting. `ListAsync` reads the origin URL, then each on-screen branch's creation (`IGit.BranchCreatedAtAsync`, `git reflog show`) one after another, then the host's listing in one of four `SemaphoreSlim` slots shared by `gh` and `az`.
- **`WorktreeInventory.ScanAsync`** reads stale repositories' layouts (`RepositoryLayout`: the worktree listing, whose `GitWorktreeEntry.Commit` is each worktree's head, the branch listing and the after-merge counts), and for every live worktree `WorktreeInspector.CountWithoutLastCommitAsync`: `git status --porcelain` and `git rev-list --count HEAD --not --remotes`, every scan. A layout is reused until `StaleRepositories` marks it (a `refs`, `packed-refs`, `FETCH_HEAD`, `config` or worktree `HEAD` change, `ChangeFilter`), F5, an action's reload, an overflow or `RefreshTimes.WorktreeLayout` (five minutes).
- **`LaunchHold`** keeps the schedules from coming due during a launch; when it ends, the first tick refreshes both tabs, and the enrichment's `RefreshStaleAsync` lands while the scan is still reading.
- **`SessionRowEnricher.LocateAsync`** keeps `Located` and `NotARepository` answers alike for `RefreshTimes.SessionFolder` (30 s).

## Goals / Non-Goals

**Goals:**
- Fewer processes at rest and no `az` competing with the scan after a launch, with every row showing what it shows today.

**Non-Goals:**
- Changing what any cell or flag means, or the pull-request window.
- Batching several branches' counts into one git run (see Decisions 3, alternatives).

## Decisions

1. **Two host slots, not four.** `slots` becomes `new(2)`. With about 4 Azure DevOps and 6 GitHub repositories on screen and a 60-second window, two slots finish a minute's lookups in about 10 s of `az` and 3 s of `gh`. *Alternative:* separate pools for `gh` and `az`; more code for the same effect at this scale.

2. **A scan gate the catalogue waits on.** A new `Application\GitReadGate` (counted, like `LaunchHold`): `WorktreeInventory.ScanAsync` holds it from its first git read until it returns (released in a `finally`), and `PullRequestCatalogue.InASlotAsync` awaits `WhenQuiet()` before taking a slot. The wait is only for the host program; the scan only reads the catalogue (`Find`) and never awaits a lookup, including the ones its own `RefreshStaleAsync` starts, so nothing deadlocks and no row or refresh waits. *Alternatives:* delaying lookups for a fixed time after a launch (guesses the scan's length); making the scan wait for lookups (the scan is what the user is looking at).

3. **Unpushed counts kept with the layout.** `RepositoryLayout` gains `Unpushed`, keyed by (worktree folder, head commit from `GitWorktreeEntry.Commit`), filled when counted and dropped with the layout. While the layout is reused nothing under `refs` or a worktree's `HEAD` has changed, so the head and every remote ref are as counted; when anything changes the layout is read again and the counts with it. `WorktreeInspector` gains an overload that takes a known unpushed count and reads only `git status`. A detached head's commit is written to that worktree's `HEAD` file, which `ChangeFilter` already treats as a rescan; task 2.1 pins that it also marks the repository stale. *Alternatives:* one `git rev-list --parents --branches --not --remotes` per repository counted in memory (fewer runs on a layout re-read, but a new graph walk to test and only needed if re-reads stay frequent); `--not --remotes=origin` (would count commits pushed only to another remote as unpushed).

4. **Creation read only for local branches, alongside the listing.** `RefreshStaleAsync` takes each branch with where it lives (`BranchPlace.Local` or `OriginOnly`, from the row's health: an origin row is `OriginOnly`); an origin-only branch records `RecordedTime.NotRecorded` with no git run, exactly what the failed reflog gave. `ListAsync` starts the host listing and the creation reads together and awaits both before storing the answer, so the answer still lands with its creations in place. *Alternative:* caching creations for longer; the reflog is cheap once origin-only branches are skipped, and the minute's re-read is what follows a branch made again under the same name.

5. **A separate life for an outside folder.** `RefreshTimes.SessionFolderOutside = TimeSpan.FromMinutes(5)`; `LocateAsync` keeps the answer's kind with it and compares against the life for that kind. A folder deleted meanwhile is still seen at once, as `DirectoryExists` is asked first on every refresh.

## Risks / Trade-offs

- [A missed watch leaves an unpushed count stale] → bounded by the layout's five-minute safety net, as branch rows already are; an action's reload and F5 read everything.
- [A long scan delays lookups] → a scan reading every repository can take several seconds; lookups then land a few seconds later, which the rows already tolerate (they show the last answer).
- [Two slots slow a burst after start-up] → the first scan holds the gate anyway, and the start-up burst is about ten repositories at most on the owner's machine; measured by the owner check.
- [The gate is held by a scan that throws] → it is released in a `finally`, and a test pins it.
