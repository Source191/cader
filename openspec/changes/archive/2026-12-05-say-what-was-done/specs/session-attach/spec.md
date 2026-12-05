## ADDED Requirements

### Requirement: A refused tab leaves nothing pending
When Windows Terminal refuses a session's tab, Cader SHALL forget the tab's pending registration, so the next Enter on the row opens a tab at once rather than searching for one that never opened.

#### Scenario: Enter after a refused tab
- **WHEN** Windows Terminal refused a session's tab and the user presses Enter on the row again
- **THEN** Cader opens a new tab for the session

### Requirement: A renamed session whose tab is refused is reported as renamed
When a rename succeeds and Windows Terminal refuses the tab reopened under the new name, the status line SHALL say the session was renamed and that Enter opens a new tab, as a notice.

#### Scenario: The reopened tab is refused
- **WHEN** the user renames a session shown in a tab and Windows Terminal refuses the reopened tab
- **THEN** the status line says the session was renamed and its tab was not reopened
