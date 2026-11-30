# Proposal

## Why

The README's banner says `winget install Source191.Cader`, and that command finds nothing: the package is not in winget yet. The `installation` specification already says the README does not mention winget, and `install-from-github-releases` took it out of the text on 29 November 2026, but the images were missed. The social preview and the Buy Me a Coffee cover are drawn by the same script and say it too.

**Implement with:** Sonnet 5.5 at low effort: one line of a drawing script, and the images it writes.

## What Changes

- **The header images lose the install line:** the mark, the name and the tagline stay, centred in the space. The README gives the one-liner just below, where it can be copied; it is too long to read in the image.
- **All three are remade** with `tools\New-Header.ps1`: `readme-banner.png`, `social-preview.png` and `buy-me-a-coffee-cover.png`.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None (`skip_specs`): the README already shall not mention winget.

## Out of scope

- Putting winget back once the package is approved, in the text or the images.
- The README's words and alternative text, which name no install command, and the icon.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `tools\New-Header.ps1`, `assets\header\*.png`. No version raise.
