# console-layout Specification

## Purpose
The frame the sessions and worktrees views share: two settings lines under the Cader icon, two tabs with the active one marked, the counts and the table's title on their row, a key bar that names the keys for the selected row, and one console that keeps each tab's state across switches until it quits.

## Requirements

### Requirement: Sessions and worktrees are two tabs of one screen
The console SHALL show the sessions view, the worktrees view and the Config tab as three tabs of one screen. Left and Right SHALL select the tab before and after the one shown (stopping at the ends), Esc on Worktrees or Config with no filter SHALL return to Sessions, Esc on Sessions with no filter SHALL do nothing, and a click on a tab's title SHALL select it. Each tab SHALL keep its rows, selection, filter and status message while another is shown.

#### Scenario: Switch and come back
- **WHEN** the user selects templates-sync, types a filter of "temp", presses Enter, then Right and then Left
- **THEN** the Sessions tab shows at once with templates-sync still selected and the filter "temp" still set

#### Scenario: Tab titles stay put
- **WHEN** the sessions are listed and the worktrees are scanned, and their counts change
- **THEN** the tabs read Sessions, Worktrees and Config throughout, side by side without overlapping

#### Scenario: Worktrees not yet scanned
- **WHEN** the console starts and the worktrees tab has never been opened
- **THEN** one worktree scan starts as the console opens and shows its rows once the first sessions listing has returned, and selecting the tab after it has finished lists the worktrees at once, with no waiting indicator

#### Scenario: The arrows stay with the table
- **WHEN** the Sessions tab is shown and the user presses Down twice
- **THEN** the selection moves down two rows and the Sessions tab stays shown

#### Scenario: Left and Right move between tabs
- **WHEN** the Sessions tab is shown and the user presses Right twice and then Right again
- **THEN** the Worktrees tab is shown, then the Config tab, and the third Right leaves the Config tab shown

#### Scenario: The w key
- **WHEN** the user presses w on any tab
- **THEN** no tab changes; on the Sessions tab w moves the selection to the next session that needs input, and on the other tabs nothing happens

#### Scenario: The digit keys
- **WHEN** the Sessions tab is shown and the user presses 1, 2 or 3
- **THEN** no tab changes and nothing else happens

#### Scenario: Esc on the worktrees tab
- **WHEN** the worktrees tab is shown with no filter and the user presses Esc
- **THEN** the Sessions tab is shown

#### Scenario: Esc on the Sessions tab with no filter
- **WHEN** the Sessions tab is shown with no filter, a status message showing, and the user presses Esc
- **THEN** the rows, selection and message are unchanged and the Sessions tab stays shown

#### Scenario: Go to session
- **WHEN** the user presses Enter on a worktree row with a background session inside it
- **THEN** the session opens in its own tab, or its open tab is switched to, and the Worktrees tab stays shown with its selection unchanged

### Requirement: The active tab stands out
The active tab's title SHALL be drawn in bold cyan and the other tabs' titles in grey; the tabs' frames and every join between them SHALL stay grey, and the table's header SHALL be a box closed on all four sides, its lines in the frames' grey and its column names white, so the tab shown is plain at a glance.

#### Scenario: Sessions active
- **WHEN** the Sessions tab is shown
- **THEN** its title is bold cyan, the Worktrees and Config titles grey, and the frames and the table's header box stay grey

#### Scenario: Config active
- **WHEN** the Worktrees tab is shown and the user presses Right
- **THEN** the Config title turns bold cyan and the others grey, and no frame line or join changes colour

#### Scenario: Worktrees active
- **WHEN** the Sessions tab is shown and the user presses Right
- **THEN** the Worktrees title turns bold cyan and the Sessions title grey, and no frame line or join changes colour

### Requirement: The Cader icon heads the settings
Where the terminal can draw images, the console SHALL draw the Cader icon one row high at the left of the settings row, which then starts after it; where it cannot, the console SHALL draw no icon and the settings row SHALL start at the left edge. The tabs SHALL start on the row below, or below the status line while it shows.

#### Scenario: A terminal that draws images
- **WHEN** Cader runs in Windows Terminal, which draws Sixel images, and there is no status line
- **THEN** the icon sits on the first row at the left, the settings row starts to its right, and the tab strip starts on the second row

#### Scenario: A terminal that cannot
- **WHEN** the terminal does not report image support
- **THEN** no icon is drawn and the settings row starts at the left edge

### Requirement: The counts and the table's title sit beside the tabs
On the row of the tab titles the console SHALL show, after them, the active tab's counts separated by ·: per state present a glyph, count and word in the state's colour, needs input first; or per health present a count, then how many worktrees have changes and unpushed commits. At the row's right end it SHALL show the table's title, or a failure banner, cut at its end when too long, a filter being typed before it.

#### Scenario: Mixed session states
- **WHEN** six sessions are listed, two needing input, one working, one idle, one completed and one stopped
- **THEN** the counts read ◐ 2 need input · ● 1 working · ○ 1 idle · ✓ 1 completed · ■ 1 stopped, the first in amber

#### Scenario: Worktree counts
- **WHEN** seven worktrees are listed, five ok, one locked and one broken, two with changes and two with unpushed commits
- **THEN** the counts read 5 ok · 1 locked · 1 broken · 2 with changes · 2 with unpushed commits

#### Scenario: The title at the end of the row
- **WHEN** six sessions are listed and fix-123 is selected
- **THEN** 6 sessions, selected: fix-123 ends at the right edge of the tab titles' row, and the frame's line below is a plain border

#### Scenario: A filter being typed
- **WHEN** the user has typed /tem to filter the sessions
- **THEN** the row's right end reads filter: tem_ before the title, so the typed text stays in view when the title is cut

### Requirement: The key bar names the keys for the selected row
The last two rows of the screen SHALL be a key bar of items, each a key and a word: the first row the keys that act on the selected row, then New session and, when a release is known, Update, on the Sessions and Worktrees tabs; the second row the folder and view keys. The bar SHALL show only the keys that apply to the selected and listed rows, SHALL fit 120 columns for every kind of row, SHALL run a clicked item's key and show its tooltip on hover. The help SHALL list every key.

#### Scenario: A background session is selected
- **WHEN** a running background session is selected and no stopped session or empty terminal session is listed
- **THEN** the first row reads Enter Open, x Stop, d Delete, r Rename, m Memory and n New session, and the second row w Waiting, c Copy path, f Open folder, s Open solution, p Open PR, F5 Refresh, / Filter, ? Help, ! Report and q Quit

#### Scenario: A terminal session is selected
- **WHEN** a plain claude session that has never been sent a message is selected
- **THEN** the first row reads b Adopt, d Close tab and C Close empty before n New session

#### Scenario: A stopped session is listed
- **WHEN** some listed session is stopped or failed
- **THEN** R Resume is in the first row

#### Scenario: An update is known
- **WHEN** a newer release is known
- **THEN** U Update ends the first row, and otherwise the key is listed only in the help

#### Scenario: Click an item
- **WHEN** the user clicks Enter Open
- **THEN** the selected session is opened in its own tab, as pressing Enter does

#### Scenario: The bar fits
- **WHEN** the terminal is 120 columns wide and any kind of row is selected on any tab
- **THEN** both bar rows end within the terminal's width

#### Scenario: The help names the tab keys
- **WHEN** the user presses ? on any tab
- **THEN** the help lists ← and → as choosing a tab and < and > as scrolling the columns, and lists none of 1, 2, 3, w and ,

#### Scenario: The help names Enter as Open
- **WHEN** the user presses ? on the Sessions tab
- **THEN** the help lists Enter as opening the session in its own tab or switching to it, and lists no o key and no attach in this tab

#### Scenario: The help names the folder keys
- **WHEN** the user presses ? on the Sessions or Worktrees tab
- **THEN** the help lists f as opening the folder and s as opening its solution, and lists neither e nor v

#### Scenario: The help names F5
- **WHEN** the user presses ? on any tab
- **THEN** the help lists F5 as refreshing this tab now

#### Scenario: F5 is on every tab's bar
- **WHEN** the user shows any tab on a terminal of 120 columns
- **THEN** the key bar's second row has F5 Refresh before / Filter, and clicking it refreshes the shown tab

### Requirement: The settings take one line
The first row SHALL show the versions, labels orange, values white, parts separated by a grey ·: Cader with its version and memory, then Claude and its version, with the update notice, in amber, and the below-minimum warning in their places. The repository roots and the worktree root SHALL be shown on the Config tab, not here.

#### Scenario: The row
- **WHEN** Cader 0.18.0 uses 35 MB with Claude Code 2.1.310
- **THEN** the first row reads Cader 0.18.0 (35 MB) · Claude 2.1.310, the labels orange and the values white, and no row above the tabs names a root

#### Scenario: An update is available
- **WHEN** 0.19.0 is the newest release
- **THEN** the first row reads Cader 0.18.0 (35 MB; 0.19.0 available, U to update) · Claude 2.1.310, with 0.19.0 available, U to update in amber and the rest as before

### Requirement: Only quit leaves the console
The console SHALL run as one terminal application for every tab from start to quit, and no key SHALL leave it for another program in its own tab. Quit SHALL clear Cader's tab as before.

#### Scenario: Opening a session stays in the console
- **WHEN** the user presses Enter on fix-123 on the Sessions tab with a filter of "fix" set
- **THEN** fix-123 opens in its own tab, and the console stays on screen with fix-123 selected and the filter "fix" still set

#### Scenario: Switching never leaves
- **WHEN** the user presses Right and Left ten times each
- **THEN** the tabs change at once and the console never leaves its screen

### Requirement: The status line sits under the settings row
The console SHALL show the shown tab's status line directly under the settings row and above the tabs, its mark in the column where the versions start, outside every tab, only while that tab has a message or any action it started is still running; the spinner SHALL turn until every running action has reported. The tabs, their counts and the table's title SHALL move down to make room and back up when it goes. The tabs' frame SHALL end directly above the key bar.

#### Scenario: A message under the settings row
- **WHEN** the user presses c on fix-123 in the Sessions tab
- **THEN** the row under the versions says the folder was copied, the tab titles are on the row under it, and the detail pane's last line is the last row inside the frame, directly above its bottom edge and the key bar

#### Scenario: Nothing to say
- **WHEN** no key has reported anything on the Sessions tab and no action is running
- **THEN** the tab strip starts on the row under the versions and the tabs' frame ends on the row just above the key bar

#### Scenario: Nothing to say on Config
- **WHEN** the Config tab is shown with Worktree root selected and no key has reported anything
- **THEN** there is no status line and the tab strip starts on the row under the versions

#### Scenario: The line follows the tab shown
- **WHEN** the Sessions tab says a folder was copied, the Worktrees tab has no message, and the user presses Right
- **THEN** there is no status line while the Worktrees tab is shown, and pressing Left shows the copied message again

#### Scenario: An action running in the Worktrees tab
- **WHEN** the user removes a worktree
- **THEN** the row under the versions shows a spinner before "Removing name" until the removal reports its outcome

#### Scenario: Nothing under the detail pane
- **WHEN** the status line is showing
- **THEN** nothing is drawn under the detail pane inside the tab's frame

#### Scenario: Two actions overlap
- **WHEN** the user presses d on one worktree and, before it reports, d on another, and the first reports
- **THEN** the spinner keeps turning before the second's working text until the second reports, and only then is the mark drawn

### Requirement: A long message wraps
A message wider than the screen SHALL wrap at spaces onto further rows, each starting under the first row's words, up to three rows; a word wider than a row SHALL be broken at the row's end and carried on the next, and a message that needs more than three rows SHALL end its third with an ellipsis.

#### Scenario: Two rows at 120 columns
- **WHEN** a message of 150 characters is shown on a terminal 120 columns wide
- **THEN** the message takes two rows under the versions, broken at a space, and the tabs start on the row after them

#### Scenario: Too long for three rows
- **WHEN** a message would need four rows at the terminal's width
- **THEN** it takes three rows and the third ends with …

### Requirement: Every message has a tone
The status line SHALL start with its message's tone: a green ✓ when something was done, an orange ! when the key was refused or did part of what was asked, a red ✗ when it failed, and a cyan spinner while an action runs, the words in the same colour. A message saying how a setup is changed SHALL be plain white with no glyph. A message reporting a result and then what followed it SHALL take the tone of what followed.

#### Scenario: Something done
- **WHEN** a session started from the wizard opens in a purple tab
- **THEN** the status line reads ✓ Started and the rest of the message, in green

#### Scenario: A refusal
- **WHEN** the user presses x with no session selected
- **THEN** the status line reads ! No session selected., in orange

#### Scenario: A failure reported by the action
- **WHEN** a start from the wizard fails because the folder is not trusted
- **THEN** the status line starts with a red ✗ and gives the reason in red

#### Scenario: Background work threw
- **WHEN** an action started from a key throws
- **THEN** the status line starts with a red ✗ and gives what failed in red

#### Scenario: Part of what was asked
- **WHEN** a session is deleted but its worktree is kept because it has uncommitted changes
- **THEN** the status line starts with an orange !

#### Scenario: A result and what followed
- **WHEN** a worktree is removed, its branch is not merged, and the user answers Delete branch
- **THEN** the status line starts with a green ✓ and says the worktree was removed and the branch deleted

#### Scenario: Config's description
- **WHEN** the user presses Enter on Windows Terminal profiles on the Config tab
- **THEN** the status line says how to set them up in white with no glyph before it, and selecting a row alone shows no status line

### Requirement: A message can be closed
Every status message SHALL end with a ✕ that clears it when clicked and shows a tooltip saying so, except while an action runs. The ✕ SHALL follow the message's last word, on its last row.

#### Scenario: Closing a refusal
- **WHEN** the status line reads ! No session selected. and the user clicks the ✕ after it
- **THEN** the status line goes and the tabs move back up

#### Scenario: Nothing to close
- **WHEN** an action is running
- **THEN** there is no ✕

#### Scenario: Closing setup advice
- **WHEN** the Config tab's status line says how to set up the Windows Terminal profiles and the user clicks the ✕ after it
- **THEN** the status line goes and the tabs move back up

### Requirement: A success clears itself
A message with a ✓ SHALL clear by itself ten seconds after it appears, unless something else has replaced or cleared it first; refusals, failures and hints SHALL stay until they are closed, the selection moves or the filter changes.

#### Scenario: A copy confirmed
- **WHEN** the status line reads ✓ Copied the folder path and nothing is pressed for ten seconds
- **THEN** the status line goes and the tabs move back up

#### Scenario: A newer message survives
- **WHEN** a ✓ message appears, and five seconds later another key shows a ✓ message
- **THEN** the second message stays until ten seconds after it appeared

#### Scenario: A failure stays
- **WHEN** the status line reads ✗ and the reason a start failed, and nothing is pressed for a minute
- **THEN** the message is still shown

### Requirement: Grey text is legible
Text the console draws in grey (stopped and unknown sessions, empty worktrees, the Config tab's setup rows, dialog hints, the automated count, the tab frames and the separators between parts of a line) SHALL have a contrast ratio of at least 4.5:1 against the console's background.

#### Scenario: A stopped row
- **WHEN** a stopped session's row is drawn on the console's background
- **THEN** its text has a contrast ratio of at least 4.5:1 against that background

#### Scenario: A dialog hint
- **WHEN** the rename dialog shows its hint, Esc keeps the current name
- **THEN** the hint has a contrast ratio of at least 4.5:1 against the console's background

### Requirement: Dialog fields and highlights are legible
In every dialog, the text of an unfocused input field and of a list's chosen row once focus has moved on SHALL have a contrast ratio of at least 4.5:1 against its background, and that background SHALL have a contrast ratio of at least 3:1 against the console's own, so the field or row still stands out.

#### Scenario: An unfocused name field
- **WHEN** the rename dialog is open and focus has moved from the name field to Cancel
- **THEN** the typed name is drawn white on a background at least 4.5:1 from it and at least 3:1 from the console's background

#### Scenario: A list's chosen row after focus moves on
- **WHEN** a repository is chosen in the new-session wizard's list and focus moves to the next field
- **THEN** the chosen row stays marked, white on a background that meets the same two ratios

### Requirement: F5 refreshes the shown tab
F5 on the console SHALL refresh the shown tab at once, with no spinner and no status message: the Sessions tab lists the sessions and the Worktrees tab rescans, neither while its own refresh is already running, and the Config tab rereads its setup as showing it does. Inside a dialog F5 SHALL keep the dialog's own meaning and refresh nothing.

#### Scenario: F5 on Config
- **WHEN** the user runs `cader setup-terminal` in another tab while the Config tab is shown, then presses F5
- **THEN** the Windows Terminal profiles row reads installed

#### Scenario: F5 in the wizard
- **WHEN** the new-session wizard is open with a name typed and the user presses F5
- **THEN** the session starts as before, and no tab is refreshed by the key

### Requirement: A refresh keeps the table's place
Each table (Sessions, Worktrees and Config) SHALL keep its scroll position when its rows are refreshed or redrawn, so the rows on screen stay where they were and nothing visibly jumps. The table SHALL scroll only when the selection or the filter has changed, and then only as far as keeps the selected row on screen.

#### Scenario: A rescan partway down
- **WHEN** the Worktrees tab is scrolled down so its 30th row is selected and a rescan returns the same rows
- **THEN** the same rows are on screen and the 30th row is still selected

#### Scenario: A view scrolled with the mouse wheel
- **WHEN** the user scrolls a table with the mouse wheel away from the selected row and a refresh lands
- **THEN** the table stays where the wheel left it

#### Scenario: Down past the last row on screen
- **WHEN** the selected row is the last on screen and the user presses Down
- **THEN** the table scrolls by one row and the newly selected row is on screen

#### Scenario: Up within the rows on screen
- **WHEN** the table is scrolled down and the user presses Up with the selected row in the middle of the table
- **THEN** the selection moves up and the table does not scroll

#### Scenario: A refresh with fewer rows
- **WHEN** the table is scrolled near the end of 100 rows and a refresh returns 20
- **THEN** the table scrolls back only as far as shows the last of the 20 at its bottom

### Requirement: The table's title never covers the counts
When the row of the tab titles has no room for the table's title after the counts, the console SHALL leave the title out rather than draw any part of it, an ellipsis included, over the counts.

#### Scenario: A 60-column pane
- **WHEN** the Sessions tab is shown on a 60 by 20 terminal and its counts reach the right edge
- **THEN** the counts read as they would at 120 columns, cut only by the terminal's edge, and no ellipsis is drawn among them

### Requirement: The key bar keeps Help and Quit on a narrow terminal
When a key bar row is wider than the terminal, the console SHALL drop items from that row's end until it fits, never dropping ? Help or q Quit, which SHALL move left to follow the last item kept. A row that fits SHALL be unchanged, and the help SHALL still list every key.

#### Scenario: A 60-column pane
- **WHEN** the Sessions tab is shown on a 60 by 20 terminal with a background session selected
- **THEN** the second row of the key bar starts c Copy path and ends ? Help and q Quit, every item it shows whole

#### Scenario: Dropped keys still answer
- **WHEN** the key bar on a 60-column terminal has dropped / Filter and the user presses /
- **THEN** the filter starts as it does at 120 columns

#### Scenario: Wide enough
- **WHEN** the Sessions tab is shown on a 120 by 36 terminal
- **THEN** the key bar is the same as before this change

### Requirement: An action already running is not started again
While an action is running for a row, the same action on the same row SHALL NOT be started again from any tab; the status line SHALL say it is still running. The same key on another row, or another action on the same row, SHALL start as usual.

#### Scenario: x pressed twice
- **WHEN** the user presses x on fix-123 and presses x again before the stop has reported
- **THEN** fix-123 is stopped once, the status line says the stop is still running, and no refusal from Claude Code is shown

#### Scenario: Another row
- **WHEN** the user presses x on fix-123 and then x on fix-456 before the first stop has reported
- **THEN** both sessions are stopped

### Requirement: Quit asks while an action is running
Pressing q while any tab has an action running SHALL ask whether to quit, with Quit and Keep open, and Esc SHALL keep the console open; with nothing running q SHALL quit at once as before.

#### Scenario: Quit during a removal
- **WHEN** the user presses q while a worktree removal is still running
- **THEN** Cader asks whether to quit while an action is running, and the removal carries on

#### Scenario: Keep open
- **WHEN** the question is shown and the user presses Esc
- **THEN** the console stays open and the removal reports as usual

#### Scenario: Nothing running
- **WHEN** no action is running and the user presses q
- **THEN** the console quits at once

### Requirement: A background refresh is marked
While a load of the shown tab runs (as the console opens, timed, started by a change on disc, by showing the tab, by F5 or after an action), the console SHALL show a dim ↻ after the tab's counts, and SHALL take it away when the load returns. No spinner SHALL turn for it.

#### Scenario: A timed listing
- **WHEN** the Sessions tab is shown and its timed listing is running
- **THEN** a dim ↻ follows the session counts until the listing returns

#### Scenario: The reload after an action
- **WHEN** the user removes a worktree and the rescan after the removal is running
- **THEN** a dim ↻ follows the worktree counts until the rescan returns

#### Scenario: Nothing running
- **WHEN** no load of the shown tab is running
- **THEN** no ↻ follows its counts

#### Scenario: A hidden tab's refresh
- **WHEN** the Sessions tab is shown and a heard change starts a worktrees scan
- **THEN** no ↻ follows the session counts because of it

### Requirement: Every question shows in full and names what it acts on
Every dialog that asks a question SHALL show every line of the question inside the dialog, above its buttons, with every character as written (an underscore included). A question about a branch SHALL name the branch and its repository and say what deleting it loses; a typed confirmation SHALL name the repository, the branch when the row is on one, and what Esc keeps.

#### Scenario: The branch a removal leaves
- **WHEN** removing a worktree leaves its unmerged branch fix_123 in Northwind.Inventory
- **THEN** the Delete branch dialog shows Branch fix_123 in Northwind.Inventory is not merged, and that its commits on no remote branch are lost if it is deleted

#### Scenario: d on a branch row
- **WHEN** the user presses d on the branch row spike-refunds of Northwind.Inventory
- **THEN** the dialog asks to delete the local branch spike-refunds in Northwind.Inventory, every line shown

#### Scenario: A forced removal
- **WHEN** the user presses D on a worktree of Northwind.Inventory on branch fix-123
- **THEN** the dialog names Northwind.Inventory and fix-123 above the folder name to type, and its last line says Esc keeps the worktree

#### Scenario: A forced branch deletion
- **WHEN** the user presses D on a branch row
- **THEN** the dialog names the repository, and its last line says Esc keeps the branch

#### Scenario: A one-line question
- **WHEN** an action is running and the user presses q
- **THEN** the Quit dialog shows its question above its buttons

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
