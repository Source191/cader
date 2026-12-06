## ADDED Requirements

### Requirement: A method from an async lambda is named by the method it was written in
A diagnostic name for a method inside an async lambda's or async local function's state machine SHALL be the type and the method the lambda or local function was written in, with no generated characters.

#### Scenario: A failure raised from an async lambda
- **WHEN** a failure is raised from an async lambda written in `DetailLoader.OriginAsync`
- **THEN** the diagnostic log names it `DetailLoader.OriginAsync`
