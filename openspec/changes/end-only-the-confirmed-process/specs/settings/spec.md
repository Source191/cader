## ADDED Requirements

### Requirement: A batch file is refused whatever trails its name
A custom executable SHALL be refused as a batch file when its name ends in `.cmd` or `.bat` once trailing dots and spaces are dropped, because Windows drops them too and runs the file through cmd.exe.

#### Scenario: A trailing dot
- **WHEN** the user saves the custom executable `C:\Tools\edit.cmd.`
- **THEN** the save is refused because it is a batch file
