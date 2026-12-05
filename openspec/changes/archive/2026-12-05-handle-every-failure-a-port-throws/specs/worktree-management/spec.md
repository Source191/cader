## ADDED Requirements

### Requirement: A prune that runs out of time is recorded once
A prune of origin's deleted branches whose git runs out of time or cannot start SHALL be recorded once per repository as a background failure, like a refusal, and SHALL never fault the scan.

#### Scenario: Offline for an hour
- **WHEN** every hourly prune of a repository's origin runs out of time
- **THEN** the diagnostic log records one failure for the repository and the Worktrees tab keeps refreshing
