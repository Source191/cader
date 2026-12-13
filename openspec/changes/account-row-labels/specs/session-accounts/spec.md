## ADDED Requirements

### Requirement: accounts.json records whether a label was renamed
Each entry of `accounts.json` SHALL record whether the user has renamed its label: false for an account Cader has just numbered, true once a rename is saved. An entry with no such record SHALL count as renamed unless its label is only digits.

#### Scenario: A new account
- **WHEN** Cader remembers a new account as 1
- **THEN** `accounts.json` records it as not renamed

#### Scenario: A rename
- **WHEN** the user renames account 1 to work
- **THEN** `accounts.json` records it as renamed

#### Scenario: An entry from an earlier version
- **WHEN** `accounts.json` holds, with no record of renaming, one account labelled Home and one labelled 2
- **THEN** Home counts as renamed and 2 does not