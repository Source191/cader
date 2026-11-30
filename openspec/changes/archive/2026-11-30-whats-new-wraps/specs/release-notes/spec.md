# release-notes Delta

## ADDED Requirements

### Requirement: The whole of each change can be read
The What's new dialogue SHALL be at most 100 columns wide and no wider than the screen, and SHALL wrap each line to its width between words, a change's later lines starting under its text and not under its bullet; a resize SHALL wrap them again. While it is open Up, Down, PageUp, PageDown, Home and End SHALL scroll the text whichever button is focused, as the mouse wheel does, and a scroll bar SHALL show when there is more than fits.

#### Scenario: A long change on a wide screen
- **WHEN** a change is 400 characters long and the screen is 190 columns wide
- **THEN** the dialogue is 100 columns wide and every word of the change is shown, its second line starting under the first line's text

#### Scenario: A narrow screen
- **WHEN** the dialogue opens on a screen 60 columns wide
- **THEN** it is 58 columns wide and no line is cut

#### Scenario: More than fits
- **WHEN** the text has more lines than the dialogue has rows and the user presses PageDown as it opens
- **THEN** the text moves down, a scroll bar shows, and Later is still focused

#### Scenario: Enter after scrolling
- **WHEN** the user scrolls the dialogue before an update and presses Enter
- **THEN** it closes and nothing is updated

#### Scenario: The window is resized
- **WHEN** the window is made narrower while the dialogue is open
- **THEN** the dialogue fits the window and its lines wrap to the new width
