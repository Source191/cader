## ADDED Requirements

### Requirement: A pull request row of the wrong shape is skipped
A pull request listing row with a property of the wrong type SHALL be left out, as one missing the property is, and the other rows SHALL be listed.

#### Scenario: A number given as text
- **WHEN** `az repos pr list` answers one row whose `pullRequestId` is text and one well-formed row
- **THEN** the well-formed row's pull request is shown
