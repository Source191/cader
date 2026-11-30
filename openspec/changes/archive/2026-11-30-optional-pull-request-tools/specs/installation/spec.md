# Spec Delta

## ADDED Requirements

### Requirement: The install script offers the pull request tools
After the prerequisites, the install script SHALL ask for each of the GitHub CLI and the Azure CLI that is missing whether to install it with winget, No unless the user says yes, saying which host's pull requests it shows, that its installer asks for an administrator and how to sign in. It SHALL NOT ask with `-SkipPrerequisites`, without winget or where no one can answer, and SHALL install Cader whatever the answer.

#### Scenario: gh is missing
- **WHEN** the one-liner runs interactively with winget and `az` but no `gh`, and the user presses Enter at the question
- **THEN** nothing but Cader is installed and the Azure CLI is not asked about

#### Scenario: Yes to the Azure CLI
- **WHEN** the user answers yes for the Azure CLI
- **THEN** winget installs `Microsoft.AzureCLI`, the azure-devops extension is added and the script says to run az login

#### Scenario: A failed install
- **WHEN** the installer is declined at its administrator prompt
- **THEN** the script says the tool was not installed and how to install it, and installs Cader
