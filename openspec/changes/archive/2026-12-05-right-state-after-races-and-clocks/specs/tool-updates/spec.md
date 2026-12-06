## ADDED Requirements

### Requirement: The daily check runs after the clock moved back
When the last update check is recorded later than the clock now reads, the daily check SHALL be due, as the update key's ask already is.

#### Scenario: The clock was two hours ahead
- **WHEN** the last check was recorded while the clock was two hours ahead and the clock has since been corrected
- **THEN** the next start checks for a newer release
