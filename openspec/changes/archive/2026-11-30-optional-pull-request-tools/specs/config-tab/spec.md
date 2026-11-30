# Spec Delta

## ADDED Requirements

### Requirement: The setup names the pull request tools
The setup rows SHALL include GitHub CLI and Azure CLI, each reading its path or not found, optional, in grey and not counted as setup to do. Enter SHALL say how to install it and sign in, and that Cader finds it when it next starts.

#### Scenario: gh is found
- **WHEN** Cader found `gh.exe` in C:\Program Files\GitHub CLI as it started
- **THEN** the GitHub CLI row reads C:\Program Files\GitHub CLI\gh.exe

#### Scenario: az is missing
- **WHEN** no `az.cmd` is on the PATH
- **THEN** the Azure CLI row reads not found, optional, and the counts beside the tabs name no setup to do for it
