# Proposal

## Why

Step 5 of `openspec\implementation-plan.md`: nine places where the 5 December 2026 review found that untidy data from outside crashes Cader or empties a listing. Eight were confirmed with a failing test:

- **Two rows with one session id** (a job adopted while its terminal session still runs): the Sessions tab, the last-prompted times and the bell each build a dictionary by session id, which throws on every refresh, so the console fails.
- **A loop of parent ids:** when the root's parent has gone and its id went to a child the root started that cannot be measured, the memory tree recurses until the stack overflows, which ends Cader outright.
- **One odd row in a listing:** a `null` or wrongly typed row in `claude agents --json` fails the whole listing, and a wrongly typed property in a pull request listing hides every pull request.
- **A projects folder Claude's own folder will not list:** reading transcripts throws instead of answering none.
- **A root that cannot be read:** opening the wizard throws.

The ninth, a root saved twice listing its repositories twice, was already fixed by step 3 (`Settings.Resolve` reads a root once).

**Implement with:** Opus 5.5 at medium effort.

## What Changes

- **Rows with one session id are kept apart:** each is listed and ordered by its own state; the bell rings once when one starts waiting, and the last-prompted time follows any of them.
- **A process appears once in a tree:** a member already in the tree is not visited again.
- **An odd listing row is skipped:** each `claude agents` row is read on its own, and a pull request row with a property of the wrong type is left out like one missing it.
- **An unlistable projects folder means no transcripts.**
- **An unreadable root is left out of the wizard.**

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-listing`: rows sharing a session id, one odd row, an unlistable projects folder, a loop of parent ids.
- `pull-requests`: a row with a property of the wrong type is skipped.
- `session-launch`: the wizard leaves out a root it cannot read.

## Out of scope

- Every other row of the implementation plan.

## Impact

- **Implement with:** Opus 5.5 at medium effort.
- **Code:** `Application\Views\SessionsViewState`, `Domain\Sessions`, `Application\SessionActivity`, `Application\StateTransitionNotifier`, `Domain\ProcessTree`, `Infrastructure\Claude\ClaudeAgentsListing`, `Infrastructure\Claude\ClaudeTranscripts`, `Infrastructure\PullRequests\PullRequestListingJson`, `Application\Launch\RepositoryCatalogue`.
- **Release:** `Version` 0.27.0-preview.7 and a CHANGELOG line.
