# Spec Delta

## MODIFIED Requirements

### Requirement: A setup row says how to change it
Enter on a setup row other than Cader SHALL change nothing and the status line SHALL say how that setup is changed: `cader setup-terminal` for the profiles and the bell, Check for updates for the update check, and that the settings file is written by this tab. Enter on the Cader row SHALL open the release notes.

#### Scenario: Profiles not set up
- **WHEN** the user presses Enter on Windows Terminal profiles
- **THEN** the status line says to run cader setup-terminal and restart Windows Terminal

#### Scenario: The Cader row
- **WHEN** the user presses Enter on the Cader row
- **THEN** the release notes dialogue opens and nothing is changed

### Requirement: The setup names the running copy
The first setup row SHALL be Cader: its version, how this copy was installed (by winget, by the install script with its channel, as a local build or by hand) and its folder, in amber naming the other copies when any is found. Its tooltip SHALL say that copies share the settings and the Windows Terminal profiles, and that Enter shows the release notes.

#### Scenario: One copy
- **WHEN** Cader 0.25.0 runs from `C:\Users\me\AppData\Local\Programs\Cader` on the preview channel and no other copy is found
- **THEN** the row reads 0.25.0, install script, previews, C:\Users\me\AppData\Local\Programs\Cader

#### Scenario: Two copies
- **WHEN** a winget copy is found as well
- **THEN** the row is amber and names the winget copy's folder

#### Scenario: The tooltip
- **WHEN** the user rests on the Cader row
- **THEN** its tooltip says that Enter shows the release notes
