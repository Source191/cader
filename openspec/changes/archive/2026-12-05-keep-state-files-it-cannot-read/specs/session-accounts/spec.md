## ADDED Requirements

### Requirement: An account entry that cannot be read loses only itself
Each entry of `accounts.json` SHALL be read on its own: an entry that leaves out a member, holds `null` for one or is `null` itself SHALL be skipped, and every other remembered account SHALL be kept with its label.

#### Scenario: One entry lacks its organisation name
- **WHEN** `accounts.json` holds the account labelled work, complete, and a second entry with no organisation name
- **THEN** the work account is still remembered with its label and the second entry is skipped
