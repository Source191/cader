## ADDED Requirements

### Requirement: The wizard leaves out a root it cannot read
A repository root that exists but cannot be listed SHALL be left out of the wizard's repositories and folders, and the wizard SHALL open with the other roots'.

#### Scenario: A root the user may not list
- **WHEN** the roots are `C:\Users\me\source\repos` and `D:\locked`, which the user may not list, and the user presses n
- **THEN** the wizard opens with the repositories under `C:\Users\me\source\repos` and offers only that root as a folder
