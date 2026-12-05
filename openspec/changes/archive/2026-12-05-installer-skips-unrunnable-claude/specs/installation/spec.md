## ADDED Requirements

### Requirement: The install script checks the Claude Code copy Cader runs
The install script's prerequisites check SHALL read the version of the Claude Code copy Cader runs: the one Claude Code's own installer puts in the user's `.local\bin` folder when there is one, otherwise the first `claude.exe` on the PATH. A copy that cannot be started SHALL be listed as missing, naming its path and that Windows would not start it, and SHALL NOT stop the script.

#### Scenario: A broken copy earlier on the PATH
- **WHEN** the user's `.local\bin\claude.exe` prints 2.1.337 and the first `claude.exe` on the PATH is a copy Windows refuses to start
- **THEN** Claude Code is not listed, as the copy Cader runs is new enough, and the copy on the PATH is never started

#### Scenario: The copy Cader runs will not start
- **WHEN** there is no `.local\bin\claude.exe` and the first `claude.exe` on the PATH cannot be started
- **THEN** Claude Code is listed as missing with that path and that Windows would not start it, Claude Code's installer is offered, and Cader is installed whatever the answer

#### Scenario: Only a copy on the PATH
- **WHEN** there is no `.local\bin\claude.exe` and the first `claude.exe` on the PATH prints 2.1.320
- **THEN** Claude Code is not listed
