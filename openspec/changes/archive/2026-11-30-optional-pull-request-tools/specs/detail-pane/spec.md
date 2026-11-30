# Spec Delta

## ADDED Requirements

### Requirement: The pane says why a pull request is not shown
On the Worktrees tab the pane's PR line SHALL name the reason when a row's pull request could not be looked up, and SHALL read none only when the host listed none for the branch.

#### Scenario: gh is not installed
- **WHEN** a worktree of a GitHub repository is selected and `gh` was not found
- **THEN** the PR line reads needs the GitHub CLI (gh)

#### Scenario: Not signed in
- **WHEN** the lookup answered that the user must sign in to the Azure CLI
- **THEN** the PR line reads sign in with az login

#### Scenario: No pull request
- **WHEN** the host lists no pull request for the branch
- **THEN** the PR line reads none
