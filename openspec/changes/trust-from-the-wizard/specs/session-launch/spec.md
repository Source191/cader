## ADDED Requirements

### Requirement: The wizard opens a tab to trust a marked repository
With a choice marked as not trusted yet selected, the wizard SHALL offer Trust in Claude Code (F7), which opens a Claude Code tab in that folder for its trust prompt and keeps the wizard open with everything typed. The tab SHALL start no session and its script SHALL hold no text typed in the wizard. With an unmarked choice selected, F7 SHALL do nothing and the button SHALL not show.

#### Scenario: Trust from the wizard
- **WHEN** the user selects Northwind.Billing, marked as not trusted yet, types a name and presses F7
- **THEN** a Claude Code tab opens in Northwind.Billing showing the trust prompt, and the wizard is still open with the name typed

#### Scenario: The mark goes once trusted
- **WHEN** the user accepts the trust prompt in that tab and returns to the wizard
- **THEN** Northwind.Billing is no longer marked, and F5 starts the session

#### Scenario: A trusted choice
- **WHEN** the selected choice has no mark
- **THEN** no Trust in Claude Code button shows and F7 does nothing
