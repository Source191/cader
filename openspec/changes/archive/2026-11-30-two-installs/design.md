# Design

## Context

See proposal.md, Why. The winget package is not approved yet (winget-pkgs#479528, open on 30 November 2026), so the winget paths are exercised only through mocked functions and `TestDrive` folders. Where winget puts a package and what `winget uninstall` refuses are in `.claude\rules\winget.md`.

## Goals / Non-Goals

**Goals:** nothing is deleted that the user was not shown; a removal half done says exactly what is left.

**Non-Goals:** running winget in a test; guessing at copies outside known places.

## Decisions

- **Copies are found by folder, in both languages:** the script and `Application\InstalledCopies` look at `%LOCALAPPDATA%\Programs\Cader`, `Source191.Cader_*` under both WinGet `Packages` roots, `%LOCALAPPDATA%\Cader\local`, and the first `cader.exe` on the PATH outside those. Asking `winget list` was rejected: about two seconds, and it can prompt for source agreements.
- **Stop on a first install, warn on an update:** the folder `Programs\Cader` already holding `cader.exe` tells them apart. Stopping an update would strand a machine that already has both.
- **One question for everything:** the list, then `Remove all of these? [y/N]`. A numbered menu was rejected as harder to answer and to mock. The settings question follows only when no copy is left, as a remaining copy uses them.
- **Order of a full removal:** check that no Cader runs from any copy found (nothing changed if one does); `setup-terminal --remove --yes` by the first copy that can run it; winget's copy; the script's folder and PATH entry; `local`; the settings. winget goes before the folders so its refusal is known while the rest can still be described.
- **Whose profile:** `TerminalFragment` reads the console profile's `commandline` back. `setup-terminal --remove` keeps its meaning (it removes the fragment); the script runs it only when no copy stays or the profile names the copy being removed, comparing paths in any case. An unreadable fragment counts as another copy's and is left, and the script says so.
- **`ConsoleTab`** uses the profile only when that path is this copy's executable or winget's link to it; otherwise `cader.exe` by full path, which is today's branch for a machine with no fragment.
- **Config row:** `SetupItem.ThisCopy`, read in `SetupFactsReader` with the other setup, guarded on its own like them, so a refused folder reads as could not be read.

## Risks / Trade-offs

- [winget's package folder name may change] → the glob is `Source191.Cader_*`, the shape seen on 2 November 2026; the worst case is today's behaviour.
- [A local-manifest winget install cannot be removed by id (`0x8A150014`)] → reported with the by-hand command, never treated as removed.
- [The fragment's JSON may be edited by hand] → parsed with the same tolerance as Terminal's settings; unreadable is left alone.
