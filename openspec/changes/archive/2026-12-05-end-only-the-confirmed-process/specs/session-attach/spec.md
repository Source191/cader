## ADDED Requirements

### Requirement: A process is ended only while it is the one confirmed
Cader SHALL end a process only after reading, through the handle it ends it with, that the process started at the time confirmed for it; a process with that id that started at another time SHALL be left running.

#### Scenario: An id given to another process
- **WHEN** a session's process has ended and Windows has given its id to another process before Cader ends it
- **THEN** the other process keeps running
