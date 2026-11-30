## MODIFIED Requirements

### Requirement: The update key updates Cader in a new tab
`U` in the sessions and worktrees views SHALL open the What's new dialogue and, when Update now is chosen for a winget or script install, open a Windows Terminal tab that waits for this Cader to exit and updates it as its install kind needs; Cader SHALL then quit. When the update succeeds, the tab SHALL open Cader in a fresh tab that sets its own title and colour, in the Cader profile when it is installed, and close itself. Background sessions SHALL keep running.

#### Scenario: Confirmed update
- **WHEN** an update to 0.10.0 is available to a winget or script install and the user presses `U` and chooses Update now
- **THEN** a tab titled for the update opens, Cader quits, the tab updates Cader, opens Cader 0.10.0 in a fresh tab and closes, and every background session is still listed

#### Scenario: Cader's own title and colour after the update
- **WHEN** the update succeeds and Cader 0.10.0 starts in its fresh tab
- **THEN** the tab shows Cader's own title and colour, not the update tab's

#### Scenario: The Cader profile is installed
- **WHEN** `cader setup-terminal` has installed Cader's profiles and the update succeeds
- **THEN** the fresh tab opens in the Cader profile

#### Scenario: No Cader profile
- **WHEN** Cader's profiles are not installed and the update succeeds
- **THEN** the fresh tab runs Cader by its full path, with no fixed title or colour

#### Scenario: Cancelled
- **WHEN** the user presses `U` and chooses Later or presses Esc
- **THEN** nothing is opened and Cader stays on the same view and selection

#### Scenario: Update fails
- **WHEN** `winget upgrade` or the install script fails in the update tab, for example because another Cader still runs or winget has not yet indexed the release
- **THEN** the tab stays open showing the failure and a hint for that install kind, and Cader is not started again

#### Scenario: No update known
- **WHEN** the user presses `U` and no newer release is recorded, or the check is off
- **THEN** no dialog opens and the status line says that Cader is up to date or that the check is off
