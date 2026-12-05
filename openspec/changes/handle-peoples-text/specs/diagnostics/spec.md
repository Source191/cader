## ADDED Requirements

### Requirement: A prerelease Claude Code version is recorded by its release part
The start line SHALL record a Claude Code version with a prerelease label or build metadata by its release part.

#### Scenario: A beta Claude Code
- **WHEN** `claude --version` prints 2.2.0-beta.1
- **THEN** the start line records Claude Code 2.2.0
