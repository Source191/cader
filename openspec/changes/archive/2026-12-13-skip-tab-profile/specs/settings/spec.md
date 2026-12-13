## ADDED Requirements

### Requirement: The PowerShell profile setting is kept in the settings file
`config.json` SHALL hold Run PowerShell profile as `runPowerShellProfile`, `true` or `false`, and a file written by Cader SHALL always name it. A missing property in a file Cader reads SHALL read as `false`; a value that is not `true` or `false` SHALL read as a corrupt file does, every setting its default. A saved change SHALL apply to the next tab Cader opens without a restart.

#### Scenario: Off by hand
- **WHEN** `config.json` holds `runPowerShellProfile` of `false`
- **THEN** the PowerShell profile row reads off and a session's next tab starts PowerShell without the profile

#### Scenario: Not a true or false
- **WHEN** `config.json` holds `runPowerShellProfile` of `"yes"`
- **THEN** Cader starts with every default, as it does for a corrupt file, and nothing exits

#### Scenario: Written back
- **WHEN** Run PowerShell profile is off and the user saves any setting from the Config tab
- **THEN** `config.json` names `runPowerShellProfile` of `false`

#### Scenario: Reset
- **WHEN** Run PowerShell profile is on, the user resets it and answers yes
- **THEN** it reads off and `config.json` names `runPowerShellProfile` of `false`

### Requirement: The PowerShell profile setting is decided once
When the console starts and `config.json` does not name `runPowerShellProfile`, Cader SHALL decide it once, before it records this run, and save it: on when `last-run.json` records an earlier run of Cader, so an install used before keeps the profile in its tabs, and off when no run is recorded, as for a new install. A `config.json` that exists but cannot be read SHALL be left as it is, and the setting SHALL read as off until a save. `cader here` SHALL decide nothing.

#### Scenario: A new install
- **WHEN** the console starts for the first time, with no `config.json` and no `last-run.json`
- **THEN** `config.json` names `runPowerShellProfile` of `false` and the PowerShell profile row reads off

#### Scenario: An upgrade
- **WHEN** the console starts with a `config.json` from an earlier version that names no `runPowerShellProfile` and a `last-run.json` recording 0.26.0
- **THEN** `config.json` names `runPowerShellProfile` of `true`, every other setting is as it was, and the PowerShell profile row reads on

#### Scenario: An upgrade that never saved a setting
- **WHEN** the console starts with no `config.json` and a `last-run.json` recording 0.26.0
- **THEN** `config.json` names `runPowerShellProfile` of `true` and every other setting reads as its default

#### Scenario: Already decided
- **WHEN** the console starts with `config.json` naming `runPowerShellProfile` of `false` and a `last-run.json` recording 0.26.0
- **THEN** the setting stays off and `config.json` is not written

#### Scenario: A file that cannot be read
- **WHEN** the console starts with a `config.json` that is not valid JSON and a `last-run.json` recording 0.26.0
- **THEN** `config.json` is left as it is, every setting reads as its default and the PowerShell profile row reads off
