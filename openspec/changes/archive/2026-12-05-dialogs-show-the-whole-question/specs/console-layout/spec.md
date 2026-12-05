## ADDED Requirements

### Requirement: Dialogs show the whole question
A question, the rename prompt and the typed confirmation's warning SHALL wrap between words to the dialog's width, a word wider than it broken at the edge, and the dialog SHALL grow a row for each line, so no character is cut.

#### Scenario: A long branch in a long repository
- **WHEN** the user deletes a branch whose name and repository together run past the dialog's width
- **THEN** the question wraps onto another line and every character shows

### Requirement: The first button is the default
In a question with buttons, the first button, which does what the question asks, SHALL be the one Enter presses.

#### Scenario: Enter on a question
- **WHEN** a question with Delete branch and Keep opens and the user presses Enter
- **THEN** Delete branch is pressed

### Requirement: A line break in a status message starts a row
A line break in a status message's words SHALL start a new row of the status line.

#### Scenario: git's words over two lines
- **WHEN** a failure's words end with git's message on a line of its own
- **THEN** the status line shows it on its own row

### Requirement: The selection stays on screen as rows arrive above it
When rows arrive or go above the selected row, the table SHALL scroll just far enough to keep the selected row on screen.

#### Scenario: Five sessions start above the selection
- **WHEN** the selected row is the last on screen and five rows arrive above it
- **THEN** the table scrolls down five rows and the selection is still shown
