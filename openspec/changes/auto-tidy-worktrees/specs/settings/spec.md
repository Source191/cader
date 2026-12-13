## ADDED Requirements

### Requirement: The tidy-up setting is kept in the settings file
`config.json` SHALL hold Tidy up automatically as `tidyUpAutomatically`, `true` or `false`, and a file written by Cader SHALL always name it. A missing property SHALL read as `false`, for a new install and an upgrade alike; a value that is not `true` or `false` SHALL read as a corrupt file does, every setting its default. A saved change SHALL apply from the next scan without a restart.

#### Scenario: A file from an earlier version
- **WHEN** `config.json` names no `tidyUpAutomatically`
- **THEN** Tidy up automatically reads off and nothing is removed without asking

#### Scenario: On by hand
- **WHEN** `config.json` holds `tidyUpAutomatically` of `true`
- **THEN** the Tidy up automatically row reads on and the next scan tidies up

#### Scenario: Not a true or false
- **WHEN** `config.json` holds `tidyUpAutomatically` of `"yes"`
- **THEN** Cader starts with every default, as it does for a corrupt file, and nothing exits

#### Scenario: Reset
- **WHEN** Tidy up automatically is on, the user resets it and answers yes
- **THEN** it reads off and `config.json` names `tidyUpAutomatically` of `false`
