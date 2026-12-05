## ADDED Requirements

### Requirement: A cut never splits a character
Where text is cut to fit a cell or the detail pane, a character outside the Basic Multilingual Plane (an emoji) SHALL be kept whole or left out, never cut in half.

#### Scenario: An emoji at the edge of the NAME column
- **WHEN** a session's name has an emoji where the NAME column cuts it
- **THEN** the emoji is left out before the ellipsis and no replacement mark shows

### Requirement: The more line is labelled when it stands alone
When a worktree's unpushed commits are counted but none could be listed, the detail pane's line saying how many more SHALL carry the Unpushed label.

#### Scenario: No commit listed
- **WHEN** a worktree has 7 unpushed commits and none was listed
- **THEN** the detail pane shows "Unpushed … 7 more"
