## ADDED Requirements

### Requirement: A launch that runs out of time fails with its reason
A launch whose git or claude runs out of time or cannot start SHALL fail with that reason, in the wizard's status line and, for `cader here`, on standard error with exit code 1; the early fetch of origin's default branch SHALL never fault.

#### Scenario: claude never answers
- **WHEN** the user runs `cader here` and `claude --bg` does not finish within its time limit
- **THEN** Cader says it could not start because claude did not finish in time, and exits 1
