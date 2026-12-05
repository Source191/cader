## ADDED Requirements

### Requirement: A logged-out answer is read as logged out
When `claude auth status --json` exits 1 and its JSON says `loggedIn` is false, Cader SHALL read the login as logged out and keep that answer as long as any other; any other answer with exit 1 SHALL be read as not read.

#### Scenario: Logged out
- **WHEN** the user is logged out of Claude Code and Cader reads the login
- **THEN** the login reads as logged out and is not asked for again within fifteen minutes
