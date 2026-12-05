## ADDED Requirements

### Requirement: A release found is offered when its record cannot be written
When the update check finds a release but cannot write its record, Cader SHALL still offer the release found, and SHALL ask again at the next check because nothing was recorded.

#### Scenario: A held record file
- **WHEN** the daily check finds 0.10.0 while the update check record file is held by another program
- **THEN** the settings row and the update key offer 0.10.0
