# Spec Delta

## ADDED Requirements

### Requirement: The update reopens the copy it updated
After an update the fresh tab SHALL run the copy that was updated: in the Cader profile when that profile starts this copy, otherwise by the copy's full path.

#### Scenario: The profile starts another copy
- **WHEN** the Cader profile starts the winget copy and the user updates the script copy with `U`
- **THEN** the fresh tab runs `cader.exe` from `%LOCALAPPDATA%\Programs\Cader`

#### Scenario: The profile starts this copy
- **WHEN** the Cader profile starts the copy that was updated
- **THEN** the fresh tab opens in the Cader profile
