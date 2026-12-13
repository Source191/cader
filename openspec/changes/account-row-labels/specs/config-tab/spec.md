## MODIFIED Requirements

### Requirement: The Config tab lists the remembered accounts
After the setup rows the Config tab SHALL have an Accounts heading, then one row per remembered account in label order: SETTING reads the label alone once the user has renamed it, and Account and its label before; VALUE reads its email and organisation, then logged in now for the current login. The heading SHALL behave as the Setup heading does, and neither it nor the account rows SHALL count as settings or setup to do. With no remembered account there SHALL be neither heading nor rows.

#### Scenario: Two accounts
- **WHEN** Cader remembers accounts the user renamed work, me@northwind.example in Northwind Traders, logged in now, and personal, me@home.example
- **THEN** after the setup rows the table reads Accounts, then personal with me@home.example and its organisation, then work with me@northwind.example · Northwind Traders · logged in now

#### Scenario: A numbered account
- **WHEN** Cader remembers an account it numbered 1 and one the user renamed Home
- **THEN** the account rows read Account 1 and Home

#### Scenario: Renamed to a number
- **WHEN** the user renames an account 7
- **THEN** its row reads 7

#### Scenario: No account remembered
- **WHEN** Cader has never seen a login
- **THEN** the Config tab has no Accounts heading and no account rows

#### Scenario: The heading is stepped over
- **WHEN** the last setup row is selected and the user presses Down
- **THEN** the first account row is selected

#### Scenario: Not counted
- **WHEN** there is one root, every piece of setup is in place and two accounts are remembered
- **THEN** the counts read 8 settings and the title counts 15 rows

#### Scenario: A filter finds an account
- **WHEN** the user filters by northwind
- **THEN** the table shows only the account rows whose label, email or organisation holds northwind, with no heading
