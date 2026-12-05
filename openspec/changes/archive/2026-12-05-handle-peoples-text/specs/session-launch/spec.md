## ADDED Requirements

### Requirement: A worktree slug is short and never a device name
A worktree's slug SHALL be at most 40 characters, cut at the last hyphen within them or else at the limit, and a slug that is a Windows device name (`con`, `prn`, `aux`, `nul`, `com1` to `com9`, `lpt1` to `lpt9`) SHALL end with `-session`.

#### Scenario: A session named con
- **WHEN** the user starts a session named con in a new worktree
- **THEN** its branch is con-session

### Requirement: A drive root is named for its drive
`cader here` with no name at the root of a drive SHALL name the session for the drive, such as `D drive`.

#### Scenario: cader here at D:\
- **WHEN** the user runs `cader here` in `D:\`
- **THEN** the session is named D drive
