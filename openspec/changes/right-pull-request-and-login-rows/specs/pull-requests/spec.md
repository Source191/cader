## ADDED Requirements

### Requirement: A fork's pull request is not a branch's
Cader SHALL leave out of every GitHub listing a pull request whose head is in another repository, so a fork's branch of the same name never shows its pull request on this repository's row.

#### Scenario: A fork opens a pull request from its own fix-123
- **WHEN** the repository's branch fix-123 has no pull request and a fork's fix-123 has one
- **THEN** the row for fix-123 shows no pull request

### Requirement: A short listing answers every branch
When the repository's listing holds fewer than 100 pull requests, a branch missing from it SHALL have no pull request, whatever its name, and is never looked up on its own.

#### Scenario: An unsafe Azure DevOps branch with no pull request
- **WHEN** an Azure DevOps repository lists 12 pull requests and none is from fix/50%-off
- **THEN** the row for fix/50%-off shows no pull request

### Requirement: A branch's failed lookup is tried again after three minutes
A branch's own lookup that failed SHALL be kept for three minutes, as a repository's failure is; one that answered SHALL be kept for fifteen.

#### Scenario: gh fails once
- **WHEN** an old branch's own lookup fails and the branch is still on screen three minutes later
- **THEN** Cader looks it up again
