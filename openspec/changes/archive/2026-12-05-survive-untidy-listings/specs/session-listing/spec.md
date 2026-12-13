## ADDED Requirements

### Requirement: Untidy listings never fail the console
Two rows sharing a session id SHALL each be listed by its own state, a `claude agents` row that is `null` or has a value of the wrong type SHALL be skipped with the rest listed, a projects folder that cannot be listed SHALL read as no transcripts, and a process SHALL appear at most once in a session's process tree.

#### Scenario: An adopted job beside its terminal session
- **WHEN** the listing holds a stopped job and a waiting terminal session with one session id
- **THEN** the Sessions tab lists both, the waiting one first

#### Scenario: A loop of parent ids
- **WHEN** a session's process has a child that cannot be measured and holds the id of the session's long-gone parent
- **THEN** the session's memory is counted once for each process and Cader keeps running
