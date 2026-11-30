# Proposal

## Why

The times that decide how often Cader refreshes, rereads or reuses something are in eleven files, though they work together: the session listing's 30 seconds against its folder cache's 30, the scan's 15 seconds against a layout's five minutes, the pull request windows against both. Two have already drifted from their words: `Settings.SessionsRefreshWhenUnset` is 30 with a comment saying 5, and `docs\performance-monitoring.md` still says 5.

A scan of the compiled assemblies for boxing (30 November 2026) found nothing that matters to performance: 62 of the hits are the compiler's throw in a closed switch, most of the rest record `ToString` code. One is on a row path: `WorktreeHealthKind.ToString()` in the HEALTH cell's words and the Worktrees filter.

**Implement with:** Sonnet 5.5 at medium effort: mechanical moves the compiler checks, no behaviour change.

## What Changes

- **`Domain\RefreshTimes`,** one static class, holds the cadences and cache lives, each with a line saying what it trades: sessions 30 s, worktrees 15 s, change gathering 500 ms and spacing 1 s, session folder 30 s, worktree layout 5 min, pull requests 60 s, unavailable 3 min and branch 15 min, login 15 min and 1 min, git email 10 min, origin prune 1 h, fetched base 1 min, update check 24 h, the pane's rest 150 ms.
- **Timeouts, thresholds and retries stay** where they are used: a stall, a slow child, a process's end, a folder retry, a settle time. They describe one piece of code and no other reads them.
- **A fact:** `SourceConventionsShould` fails for a new `TimeSpan` field outside `RefreshTimes` that is not on its short list of local ones.
- **Boxing:** a health's word is a closed switch, and the filter uses it.
- **Words:** the stale comment and `performance-monitoring.md`.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None (`skip_specs`).

## Out of scope

- Changing any value, or making more of them settings.
- The boxing inside .NET's own libraries, which the scan does not see, and that of `HasFlag` (the JIT removes it), COM calls (which need it) and the enumerators of a once-a-minute JSON read.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `Domain\RefreshTimes` (new) and the eleven files that held a value; `WordingOfScreens.HealthWord`, `WorktreesViewState`; `SourceConventionsShould`, `SentenceLiteralsShould` if it reads the moved words; `docs\performance-monitoring.md`; `console-refreshing.md`; `CHANGELOG.md` (Internal) and `Version`.
