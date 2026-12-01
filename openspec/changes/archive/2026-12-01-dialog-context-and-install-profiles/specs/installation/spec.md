# installation Delta

## ADDED Requirements

### Requirement: A first install offers the Windows Terminal profiles
After a first install with no Cader fragment, the install script SHALL ask once, Yes unless the answer is no, and on Yes run the installed `cader setup-terminal --yes`. Otherwise it SHALL still install Cader and name the command. An update SHALL NOT ask or run setup.

#### Scenario: A first install
- **WHEN** the user installs Cader for the first time and presses Enter at the profiles question
- **THEN** the installed `cader setup-terminal --yes` runs and the script says to restart Windows Terminal

#### Scenario: The user says no
- **WHEN** the user answers n at the profiles question
- **THEN** setup does not run, Cader is installed, and the script names `cader setup-terminal`

#### Scenario: Nobody to answer
- **WHEN** a first install runs with its input redirected
- **THEN** nothing is asked, setup does not run, and the script names `cader setup-terminal`

#### Scenario: An update
- **WHEN** the script, or U, updates an installed copy
- **THEN** it asks nothing about the profiles and does not run setup, so profiles the user removed stay removed and chosen sounds stay

#### Scenario: Setup fails
- **WHEN** `cader setup-terminal --yes` exits 1
- **THEN** Cader stays installed and the script says setup failed and how to run it again
