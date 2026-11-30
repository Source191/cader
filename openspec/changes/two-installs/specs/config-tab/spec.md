# Spec Delta

## ADDED Requirements

### Requirement: The setup names the running copy
The first setup row SHALL be Cader: how this copy was installed (by winget, by the install script with its channel, as a local build or by hand) and its folder, in amber naming the other copies when any is found. Its tooltip SHALL say that copies share the settings and the Windows Terminal profiles.

#### Scenario: One copy
- **WHEN** Cader runs from `C:\Users\me\AppData\Local\Programs\Cader` on the preview channel and no other copy is found
- **THEN** the row reads install script, previews, C:\Users\me\AppData\Local\Programs\Cader

#### Scenario: Two copies
- **WHEN** a winget copy is found as well
- **THEN** the row is amber and names the winget copy's folder
