## ADDED Requirements

### Requirement: The newest Rider is chosen by its build
Cader SHALL choose the Rider install whose `build.txt` names the highest build, whichever place installed it (Program Files, JetBrains Toolbox or the user's Programs folder); installs without a readable `build.txt` SHALL rank below those with one.

#### Scenario: A newer Rider under Program Files
- **WHEN** Rider 2026.1 is installed under Program Files and Rider 2025.2 by Toolbox
- **THEN** f opens folders in Rider 2026.1
