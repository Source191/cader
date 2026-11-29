## Why

`SessionRowEnricher.LocateAsync` keeps every answer about a session's folder for 30 seconds (`CacheWindow`), and that includes the answer it gives when git fails: `SessionLocation.Outside`. So one failed `git rev-parse` (git ending with an error other than "not a git repository", or the folder vanishing between the existence check and git starting) shows a session as not in a repository, under a heading of its own with no pull request, for up to 30 seconds, though the next refresh would have found it. `GitCli`'s email cache already never keeps a failed read; the folder cache should not either.

**Implement with:** Sonnet 5.5 at low effort: one port answer split in three and one cache rule in `SessionRowEnricher`, each pinned by a sociable test over `FakeProcessRunner` and `FakeTimeProvider`, with no design choice left open.

## What Changes

- Locating a session's folder tells apart "git says this folder is outside a repository" from "git failed".
- A failed read is not kept, so the next refresh asks git again; for that refresh the row shows the folder's last good answer, or outside a repository when there is none.
- A folder git really says is outside a repository is still kept for the 30-second window, as is every successful answer.
- No change to what a row shows when git answers.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-listing`: a failed read of a session's folder is asked again on the next refresh rather than kept for 30 seconds.

## Delivery

- **Order:** builds after `lighter-git-reads` (#391) merges, on its single `IGit.LocateAsync`; not part of the stack in `openspec\implementation-plan.md`. It touches `SessionRowEnricher`, which #391 and `fewer-background-polls` (#392) also change, so it starts once both are on `main`.
- **Together:** one pull request.

## Out of scope

- A `git` run that times out: it throws `ProcessTimedOutException`, which fails the whole sessions refresh with the load banner and keeps the previous rows; nothing is cached, so the next refresh already asks again.
- The cache window itself, and the other callers of git's location queries.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `Ports\IGit.LocateAsync` and `Ports\GitLocation`: a closed answer (located, not a repository, failed) in place of a nullable one.
- `Adapters\Git\GitCli`: exit 128 with git's "not a git repository" is not a repository; any other failure is failed.
- `Application\SessionRowEnricher`: a failed answer is returned but not stored.
- `CHANGELOG.md` and `Version` in `src\Source191.Cader\Source191.Cader.csproj`.
