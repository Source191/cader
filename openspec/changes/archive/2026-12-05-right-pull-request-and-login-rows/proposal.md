# Proposal

## Why

Step 8 of `openspec\implementation-plan.md`: four rows where the 5 December 2026 review found a wrong pull request or login on a row. All four were confirmed with a failing test:

- **Logged out read as not read:** `claude auth status --json` exits 1 when logged out, printing its JSON all the same, so `ClaudeCli.LoginAsync` answered `NotRead`, and the account was asked again every minute instead of every fifteen.
- **A fork's pull request on a row:** `gh pr list --head fix-123` matches the branch name alone, so a fork's pull request from its own `fix-123` showed as this repository's branch's, with its state and head commit.
- **An unsafe Azure branch in a short listing** said its name could not be given to az, though a listing under 100 holds every pull request and the branch simply has none.
- **A branch's failed lookup was kept fifteen minutes,** like a listing, so one transient gh or az failure hid that branch's pull request for a quarter of an hour; a repository's failure is kept three.

**Implement with:** Opus 5.5 at medium effort.

## What Changes

- **A logged-out answer is read as logged out,** whatever the exit code; any other answer with exit 1 is still not read.
- **A fork's pull request is never shown** on a row (`isCrossRepository`).
- **A short listing answers for every branch,** unsafe names included.
- **A branch's failed lookup is tried again after three minutes.**

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `pull-requests`: forks left out; a short listing answers every branch; a failed branch lookup is kept three minutes.
- `session-accounts`: a logged-out answer exiting 1 is read as logged out.

## Out of scope

Every other row of the implementation plan.

## Impact

- **Implement with:** Opus 5.5 at medium effort.
- **Code:** `Infrastructure\Claude\ClaudeCli`, `Infrastructure\PullRequests\GitHubPullRequests`, `Application\PullRequestCatalogue`.
- **Release:** `Version` 0.27.0-preview.10 and a CHANGELOG line.
