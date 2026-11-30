# Tasks

**Implement with:** Sonnet 5.5 at low effort.

## 1. The images

- [x] 1.1 `tools\New-Header.ps1`: remove `$install`, its line, the `> ` drawing and the install line from the synopsis. Verify: `git grep -n winget -- tools/New-Header.ps1` finds nothing.
- [x] 1.2 Remake the three images. Verify: the script's own size check, and each looked at at its shown size (800 px for the banner), centred with nothing cut.

## 2. Checks

- [x] 2.1 Verify: `Invoke-Pester test\Scripts`, `openspec validate --changes --strict`.

## Owner checks

- Upload `social-preview.png` under the repository's Settings, General, and the cover on Buy Me a Coffee: neither follows the repository.

## Workflow follow-up

- Archive the change in its pull request.
