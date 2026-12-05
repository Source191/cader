## ADDED Requirements

### Requirement: Each count line is banded by its own exit code
A problem report's child program count lines SHALL be rendered and given their order of leaving out from one snapshot of the counts, so a run counted while the report is built never shifts a line onto another's exit code or loses one.

#### Scenario: A run is counted while the report builds
- **WHEN** git runs while a problem report is being built
- **THEN** every count line in the report is left out in the order its own exit code gives

### Requirement: The page address always fits
When a problem report is still over the address limit once every line that may be left out has been, its text SHALL be cut, ending with an ellipsis and "(cut to fit the page address)", so the address is at most the limit.

#### Scenario: A crash line of many frames
- **WHEN** the last crash's line alone is too long for the page address
- **THEN** the report is cut to fit and says so, and the page opens
