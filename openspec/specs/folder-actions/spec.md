# folder-actions Specification

## Purpose
Lets the user take a row's folder, in the sessions view or the worktrees view, straight to other tools: see where it is, copy its path, open it in an editor, open its solution.

## Requirements

### Requirement: The folder is shown relative to its root
Both table views SHALL show where a row's folder is in the heading of the row's group and, on the Worktrees tab, the WORKTREE column, not a FOLDER column. A session's heading SHALL read its repository's name, or the folder's label outside a repository; a worktree's heading SHALL read its repository's name, and its WORKTREE cell the folder's slug, its inner path, or its label when not named after it.

#### Scenario: Worktree under the worktree root
- **WHEN** the worktrees view lists C:\Users\me\source\worktrees\Northwind.Orders-fix-123, a worktree of Northwind.Orders on branch fix-123, and the worktree root is C:\Users\me\source\worktrees
- **THEN** its row is under the Northwind.Orders heading and its WORKTREE cell reads fix-123

#### Scenario: Repository under a repository root
- **WHEN** a session runs in C:\Users\me\source\repos\Northwind.Orders\src\Api and the repository root is C:\Users\me\source\repos
- **THEN** its row is under the Northwind.Orders heading, which has no inner path and no branch

### Requirement: A folder's label is relative to its root
A label SHALL be the path relative to the deepest root holding it, else ~\ and the path under home, else in full.

#### Scenario: Folder outside every root
- **WHEN** a session runs in C:\Users\me\scratch\notes, which is not a repository
- **THEN** its row is under a heading reading ~\scratch\notes

#### Scenario: Folder outside home
- **WHEN** a session runs in D:\work\Northwind.Tools, which is not a repository, and no root contains it
- **THEN** its row is under a heading reading D:\work\Northwind.Tools

#### Scenario: Session in a root itself
- **WHEN** a session started with cader here runs in the repository root C:\Users\me\source\repos
- **THEN** its row is under a heading reading ~\source\repos

### Requirement: Headings and cells do not show the branch
Neither a heading nor a cell SHALL show the branch, except a branch or origin row's WORKTREE cell, which names its branch.

#### Scenario: Session in a worktree
- **WHEN** a session runs in C:\Users\me\source\worktrees\Northwind.Orders-fix-123 on branch fix-123
- **THEN** its row is under the Northwind.Orders heading, which has no slug and no branch

#### Scenario: Session in the main checkout
- **WHEN** a session runs in the main checkout C:\Users\me\source\repos\Northwind.Orders on branch main
- **THEN** its row is under the Northwind.Orders heading, which has no branch

### Requirement: The copy key puts the full folder path on the clipboard
In both table views the copy key SHALL place the selected row's full folder path on the Windows clipboard as plain text and SHALL say in the status line what it copied.

#### Scenario: Copy a session's folder
- **WHEN** the user presses the copy key on a session running in C:\Users\me\source\worktrees\Northwind.Orders-fix-123
- **THEN** the clipboard holds C:\Users\me\source\worktrees\Northwind.Orders-fix-123 and the status line says the path was copied

#### Scenario: Clipboard held by another program
- **WHEN** another program keeps the clipboard open while the user presses the copy key
- **THEN** nothing is copied and the status line says the clipboard was busy and to try again

### Requirement: The editor key opens the folder in the chosen editor
In both table views the editor key SHALL open the selected row's folder in the editor chosen in settings, without waiting for the editor to close, without passing Cader's Claude Code session markers to it, without the folder path ever being read by a command shell, and without anything the editor writes reaching Cader's screen.

#### Scenario: Open in VS Code
- **WHEN** the editor setting is VS Code and the user presses the editor key on a row
- **THEN** VS Code opens a window on that row's folder and the status line names the folder and the editor

#### Scenario: Folder with shell characters
- **WHEN** the folder is C:\Users\me\source\repos\Northwind & Co's tools
- **THEN** the editor opens that folder and no part of its name is run as a command

#### Scenario: An editor that prints as it starts
- **WHEN** the editor setting is VS Code and VS Code writes a deprecation warning to its standard error as it starts
- **THEN** VS Code opens the folder, and Cader's screen shows no line of that warning, before or after its next redraw

### Requirement: The editor key says when the editor cannot be used
When the chosen editor, preset or Custom, cannot be found or will not start, nothing SHALL be started and the status line SHALL say so in Cader's words and that the Config tab's Open folder with row chooses another.

#### Scenario: Editor not installed
- **WHEN** the chosen editor's executable cannot be found
- **THEN** nothing is started and the status line says which editor could not be found and that Open folder with on the Config tab chooses another

#### Scenario: Custom editor removed
- **WHEN** the editor setting is the Custom executable `C:\Tools\subl.exe` and that file has been deleted since it was saved
- **THEN** nothing is started and the status line says subl could not be found and that Open folder with on the Config tab chooses another, with no .NET error text

#### Scenario: Editor will not start
- **WHEN** the chosen editor's executable exists but Windows refuses to start it
- **THEN** the status line, as a failure, names the editor, gives Windows' reason and says that Open folder with on the Config tab chooses another

#### Scenario: Folder gone
- **WHEN** the selected session's working directory no longer exists
- **THEN** nothing is started and the status line says the folder no longer exists

### Requirement: The solution key opens the folder's solution
In both table views the solution key SHALL look for files ending `.sln` or `.slnx` directly in the selected row's folder and, when none are there, directly in its `src` folder. One solution found SHALL be opened; several SHALL open the one whose name matches the row's repository name, else ask the user which to open from a list of their paths relative to the folder, in a dialog whose tab title names it; none SHALL be reported in the status line.

#### Scenario: One solution
- **WHEN** the folder holds Northwind.Orders.slnx and no other solution
- **THEN** Northwind.Orders.slnx opens in the application Windows associates with .slnx

#### Scenario: Solution under src
- **WHEN** the folder holds no solution and its src folder holds Northwind.Orders.sln
- **THEN** Northwind.Orders.sln opens

#### Scenario: Several solutions, one named after the repository
- **WHEN** a worktree of Northwind.Orders holds Northwind.Orders.slnx and Northwind.Orders.Tools.slnx
- **THEN** Northwind.Orders.slnx opens without a question

#### Scenario: Several solutions, none named after the repository
- **WHEN** the folder holds Api.sln and Worker.sln and the repository is Northwind.Orders
- **THEN** a dialog lists Api.sln and Worker.sln one per line, the arrow keys move between them, Enter opens the chosen one, Esc opens nothing, and the tab reads Cader (Open solution) while the dialog is open

#### Scenario: Long solution names
- **WHEN** the folder's src folder holds Northwind.Orders.PackageConfiguration - Copy.slnx and Northwind.Orders.PackageConfiguration - temp.slnx
- **THEN** the dialog lists src\Northwind.Orders.PackageConfiguration - Copy.slnx and src\Northwind.Orders.PackageConfiguration - temp.slnx in full, each on its own line

#### Scenario: No solution
- **WHEN** neither the folder nor its src folder holds a solution
- **THEN** nothing opens and the status line says no solution was found in that folder

#### Scenario: Cader started from a Claude Code session
- **WHEN** Cader's own environment holds NO_COLOR, CLAUDECODE, CLAUDE_PID and CLAUDE_CODE_SESSION_ID and the user opens a solution
- **THEN** the application that opens the solution has none of those variables, and its other variables, such as PATH, are as Cader's

#### Scenario: Solution path with shell characters
- **WHEN** the solution is C:\Users\me\source\repos\Northwind & Co's tools\100% ^ (a)\Northwind.Orders.slnx
- **THEN** that solution opens and no part of its path is run as a command

#### Scenario: Solution gone before it opens
- **WHEN** the solution file is deleted after it was found and before it is opened
- **THEN** nothing opens, no dialog appears and the status line says the solution could not be opened and why

### Requirement: Folder keys need a folder
The copy, editor and solution keys SHALL act on every row that has a folder, including terminal and stopped sessions, SHALL say so in the status line when no row is selected, and in the worktrees view SHALL refuse a leftover row whose folder no longer exists, as the start-session and shell keys do.

#### Scenario: Terminal session
- **WHEN** the user presses the editor key on a session marked terminal
- **THEN** its folder opens in the editor

#### Scenario: Nothing selected
- **WHEN** the table is empty and the user presses the copy key
- **THEN** the status line says no row is selected

#### Scenario: Leftover folder gone
- **WHEN** the user presses the solution key on a worktrees row whose folder no longer exists
- **THEN** nothing happens and the status line names the folder as a leftover

### Requirement: A folder outside the roots is labelled from home
A folder under no configured root but under the user's home folder SHALL be labelled `~\` followed by its path relative to home, and any other folder SHALL be labelled in full. A folder that is itself a root SHALL be labelled by the same two rules.

#### Scenario: The worktree root itself
- **WHEN** a session started with cader here runs in the worktree root C:\Users\me\source\worktrees, which is not a repository
- **THEN** its WHERE cell reads ~\source\worktrees

### Requirement: A solution opens in its own application, safely
The solution key SHALL open the solution with Windows' default application for its file type, without waiting for it to close, without passing Cader's Claude Code session markers to it (the same environment the editor key gives its editor), and without any part of the solution's path being read by a command shell. When Windows has no application for the solution's file type, nothing SHALL open and the status line SHALL say that no application opens that type.

#### Scenario: Cader does not wait
- **WHEN** the user opens Northwind.Orders.slnx with the solution key and its application stays open
- **THEN** Cader's keys work at once, without waiting for that application to close

#### Scenario: No application for the type
- **WHEN** the user presses the solution key on a row whose folder holds Northwind.Orders.slnx and Windows has no application for .slnx
- **THEN** nothing opens and the status line, as a failure, says no application opens .slnx files, with no .NET or PowerShell error text

### Requirement: The folder keys are c, f and s
In the sessions and worktrees views the copy key SHALL be c, the editor key f and the solution key s; on the Config tab the copy key SHALL be c and the editor key f. The letters e and v SHALL do nothing on any tab.

#### Scenario: f opens the folder
- **WHEN** the editor setting is VS Code and the user presses f on a session running in C:\Users\me\source\worktrees\Northwind.Orders-fix-123
- **THEN** VS Code opens a window on that folder

#### Scenario: s opens the solution
- **WHEN** the user presses s on a worktree row whose folder holds Northwind.Orders.slnx and no other solution
- **THEN** Northwind.Orders.slnx opens in the application Windows associates with .slnx

#### Scenario: The old letters
- **WHEN** the user presses e or v on the Sessions, Worktrees or Config tab
- **THEN** nothing opens and the status line does not change

### Requirement: A vswhere that fails finds no Visual Studio
When vswhere cannot start, does not finish within its time limit or exits with an error, Visual Studio SHALL be treated as not found.

#### Scenario: vswhere never answers
- **WHEN** the editor is Visual Studio and vswhere does not finish within its time limit as the user presses f
- **THEN** the status line says Visual Studio was not found

### Requirement: The newest Rider is chosen by its build
Cader SHALL choose the Rider install whose `build.txt` names the highest build, whichever place installed it (Program Files, JetBrains Toolbox or the user's Programs folder); installs without a readable `build.txt` SHALL rank below those with one.

#### Scenario: A newer Rider under Program Files
- **WHEN** Rider 2026.1 is installed under Program Files and Rider 2025.2 by Toolbox
- **THEN** f opens folders in Rider 2026.1
