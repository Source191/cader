## MODIFIED Requirements

### Requirement: A stall line names the work that ran
A stall recorded as a line SHALL also name the longest piece of marked UI-thread work since the beat before (a refresh's or a detail's result being shown, a key, an action's outcome, a timer or a posted callback of the console's own, the console's layout or its drawing) by its code name and duration, or say that no marked work ran, and SHALL give how long the garbage collector paused the process since the beat before. Every piece of work the console itself runs on the UI thread SHALL be marked.

#### Scenario: A freeze after rows were shown
- **WHEN** the UI thread runs a beat 820 ms late after showing a worktrees scan's rows, which took 610 ms, and a key, which took 5 ms
- **THEN** the stall line says the UI thread stalled for 820 ms and names the worktree rows being shown and 610 ms

#### Scenario: A freeze with no marked work
- **WHEN** the UI thread runs a beat 700 ms late and no marked work ran since the beat before
- **THEN** the stall line says the UI thread stalled for 700 ms and that no marked work ran

#### Scenario: A freeze while drawing
- **WHEN** the UI thread runs a beat 900 ms late and the console's drawing took 840 ms of it
- **THEN** the stall line says the UI thread stalled for 900 ms and names drawing and 840 ms

#### Scenario: A freeze the collector caused
- **WHEN** the UI thread runs a beat 600 ms late and the garbage collector paused the process for 550 ms since the beat before
- **THEN** the stall line says the UI thread stalled for 600 ms and gives the collector's pause as 550 ms

#### Scenario: Work before the previous beat
- **WHEN** the rows were shown before one beat that ran on time, and the next beat runs 600 ms late with no marked work between them
- **THEN** the stall line says no marked work ran and does not name the rows

#### Scenario: A key that opens a dialog
- **WHEN** a key opens a dialog that stays open for 30 seconds, during which the heartbeat runs on time, and the beat after the dialog closes runs 600 ms late
- **THEN** the stall line names the key with at most the time it ran since the beat before, never the 30 seconds the dialog was open

#### Scenario: A freeze in the refresh ticker
- **WHEN** the UI thread runs a beat 1,800 ms late and the console's refresh ticker took 1,700 ms of it
- **THEN** the stall line names the refresh ticker and 1700 ms

#### Scenario: A freeze in a posted callback
- **WHEN** the UI thread runs a beat 900 ms late and the end of a sessions load, after its rows were applied, took 850 ms
- **THEN** the stall line names that callback and 850 ms

## ADDED Requirements

### Requirement: A Terminal.Gui warning names the focused view
A Terminal.Gui warning or error recorded in the log SHALL name, beside the method that raised it, the type of the view that had focus when it was raised, by its code name, or say that no view had focus. It SHALL still carry no text from Terminal.Gui's message.

#### Scenario: A warning while the table has focus
- **WHEN** Terminal.Gui logs a warning from `View.InvokeCommands` while the Sessions table has focus
- **THEN** the log line names `View.InvokeCommands` and `TableView`, and no words of Terminal.Gui's message

#### Scenario: A warning with no focus
- **WHEN** Terminal.Gui logs a warning while no view has focus
- **THEN** the log line names the raising method and says no view had focus
