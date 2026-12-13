## ADDED Requirements

### Requirement: A started session whose tab is refused is reported as started
When Windows Terminal refuses the new session's tab, the status line SHALL say the session started, with its job id, and that Enter on its row opens its tab, as a notice; it SHALL never report the start as failed.

#### Scenario: Windows Terminal refuses the tab
- **WHEN** the wizard starts a session and Windows Terminal refuses to open its tab
- **THEN** the status line says the session started and that Enter on its row opens one, and pressing n again is not needed
