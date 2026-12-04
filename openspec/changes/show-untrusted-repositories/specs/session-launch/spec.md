## ADDED Requirements

### Requirement: The wizard marks what Claude Code does not trust yet
The wizard opened with `n` SHALL mark each repository or root folder Claude Code has no trust record for, reading only Claude Code's trust flags and never writing them, and with a marked choice selected the hint line SHALL say how to trust it. When the trust records cannot be read, no choice SHALL be marked. A mark SHALL never stop a start.

#### Scenario: An untrusted repository is marked
- **WHEN** Claude Code trusts Northwind.Orders but not Northwind.Billing and the user opens the wizard with n
- **THEN** Northwind.Billing is listed as `Northwind.Billing (not trusted yet)` and Northwind.Orders has no mark

#### Scenario: The hint says how to trust it
- **WHEN** the user selects Northwind.Billing
- **THEN** the hint line says to open a tab there, run claude and accept the trust prompt

#### Scenario: Unreadable trust records
- **WHEN** Claude Code's settings file is missing, locked or not JSON
- **THEN** the wizard opens with no marks and the failure is recorded in the diagnostic log with no path or file content

#### Scenario: A mark never stops a start
- **WHEN** the user starts a session in a marked repository that Claude Code trusts after all
- **THEN** the session starts as for any other

#### Scenario: Nothing from the file is logged
- **WHEN** the trust records are read
- **THEN** the diagnostic log holds no path, account detail or other content from the file
