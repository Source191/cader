## MODIFIED Requirements

### Requirement: The install script installs previews on request
With `-Prerelease`, the install script SHALL install the GitHub Release with the highest version by semantic version precedence among those that are not drafts, prereleases included, whatever order GitHub lists them in, skipping any tag that is not a version, and SHALL record in the install folder whether it installed with `-Prerelease`, so that the update check and the update key follow the same channel. Without it, the script SHALL record the stable channel.

#### Scenario: Trying a preview
- **WHEN** the owner runs the install script with `-Prerelease` and the newest release is the prerelease 0.23.0-preview.2
- **THEN** 0.23.0-preview.2 is installed and the install folder records the preview channel

#### Scenario: GitHub lists an older preview first
- **WHEN** the owner runs the install script with `-Prerelease` and GitHub lists v0.27.0-preview.9 before v0.27.0-preview.15
- **THEN** 0.27.0-preview.15 is installed

#### Scenario: A stable release above its previews
- **WHEN** the owner runs the install script with `-Prerelease` and the releases include v0.27.0-preview.15 and v0.27.0
- **THEN** 0.27.0 is installed and the install folder records the preview channel

#### Scenario: Back to stable releases
- **WHEN** the install script runs without `-Prerelease` over a preview install
- **THEN** the newest stable release is installed and the install folder records the stable channel
