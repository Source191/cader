## ADDED Requirements

### Requirement: A session's tab can skip the PowerShell profile
While Run PowerShell profile is off, every tab Cader opens for a session (a new session, a resume, a rename, an adopt and Enter) and the trust tab SHALL start PowerShell 7 with `-NoProfile`, so the user's profile does not run before Claude Code. While it is on, they SHALL start PowerShell as before. The shell tab and the update tabs SHALL run the profile either way.

#### Scenario: Profile off
- **WHEN** Run PowerShell profile is off and the user presses Enter on a background session with no open tab
- **THEN** the new tab starts PowerShell with `-NoProfile` and attaches to the session

#### Scenario: Profile on
- **WHEN** Run PowerShell profile is on and the user starts a session from the wizard
- **THEN** the session's tab runs the user's PowerShell profile before it attaches

#### Scenario: The trust tab
- **WHEN** Run PowerShell profile is off and the user presses F7 in the wizard on an untrusted repository
- **THEN** the trust tab starts PowerShell with `-NoProfile` before it runs Claude Code

#### Scenario: The shell tab keeps the profile
- **WHEN** Run PowerShell profile is off and the user opens a shell tab on a worktree
- **THEN** the shell tab runs the user's PowerShell profile
