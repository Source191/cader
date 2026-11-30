# Spec Delta

## ADDED Requirements

### Requirement: Every changelog entry names its pull requests
Each entry the pull request check finds under Unreleased, or in a section the pull request adds, SHALL end with the numbers of the pull requests that made the change, at least one, and the check SHALL fail naming an entry that does not. Entries of earlier releases SHALL be left as they are.

#### Scenario: An entry without a number
- **WHEN** a pull request adds an Unreleased entry that does not end with a number such as (#409)
- **THEN** the pull request check fails and quotes the entry

#### Scenario: Several pull requests
- **WHEN** an entry ends with (#312, #313)
- **THEN** the check passes

#### Scenario: An earlier release
- **WHEN** an entry of 0.21.1 names no pull request
- **THEN** the check passes
