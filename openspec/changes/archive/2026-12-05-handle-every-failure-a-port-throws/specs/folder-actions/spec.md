## ADDED Requirements

### Requirement: A vswhere that fails finds no Visual Studio
When vswhere cannot start, does not finish within its time limit or exits with an error, Visual Studio SHALL be treated as not found.

#### Scenario: vswhere never answers
- **WHEN** the editor is Visual Studio and vswhere does not finish within its time limit as the user presses f
- **THEN** the status line says Visual Studio was not found
