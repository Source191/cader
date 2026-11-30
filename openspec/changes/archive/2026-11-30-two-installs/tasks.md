# Tasks

**Implement with:** Opus 5.5 at high effort. Step 2 of `openspec\implementation-plan.md`; compact only where it says. Each task is red, green, refactor, with a commit per step. winget, the PATH and every process are mocked; copies are `TestDrive` folders.

## 1. The script finds the copies

- [x] 1.1 `Get-CaderCopies` answers the script, winget (both roots), local build and PATH copies, each once. Verify: facts in a new `test\Scripts\Copies.Tests.ps1`.
- [x] 1.2 A first install beside a winget copy changes nothing and names `winget uninstall`; an update beside one installs and warns. Verify: `Install.Tests.ps1`.

## 2. The script removes them

- [x] 2.1 With more than one copy, `-Uninstall` lists them and asks once; No, Enter and a non-interactive session remove only the script copy, keep the settings unasked and say what stays. Verify: `Uninstall.Tests.ps1`.
- [x] 2.2 Yes, or `-Everything`, removes the winget copy (exact arguments), the script's folder and PATH entry, `local` and, after the settings question or at once with `-Everything`, the settings. Verify: `Uninstall.Tests.ps1`, the steps in the design's order.
- [x] 2.3 winget missing or refusing: said with the command, the rest removed, and the closing summary lists what is left. A running Cader from any copy: nothing changed. No script copy: the others are still offered. Verify: `Uninstall.Tests.ps1`.
- [x] 2.4 The profiles go only when no copy stays or the profile names the copy removed; another's or an unreadable one stays and is said. Verify: `Uninstall.Tests.ps1` with fragment fixtures.
- [x] 2.5 User guide and `installing.md` describe `-Everything` and what it never touches; README says the uninstall offers every copy. Verify: `Select-String README.md -Pattern winget` finds nothing.

## 3. Cader reopens its own copy

- [x] 3.1 `TerminalFragmentShould`: the console profile's executable is read back, and a missing, unreadable or hand-edited fragment answers that it is not known. Verify: the test.
- [x] 3.2 `WindowsTerminalShould`: `ConsoleTab` uses the profile only for this executable or winget's link to it. Verify: red first with another copy's path.

## 4. The Config row

- [x] 4.1 `InstalledCopiesShould` over the fake folders: none, one other, several, a refused folder. Verify: the test.
- [x] 4.2 `SetupItem.ThisCopy` heads the setup rows; `WordingOfConfigShould` pins its value for each kind and channel, the amber second copy, its tooltip and Enter's advice; the counts are unchanged. Verify: the tests and `SetupFactsReaderShould`.
- [x] 4.3 Composition and `SceneHost`; user guide; `Version` and the CHANGELOG line. Verify: every check in the plan's Rules.

## Owner checks

- Once the winget package is approved: both copies on one machine, `U` in each, and `-Uninstall -Everything`.

## Workflow follow-up

- Archive the change in its pull request and tick step 2.
