---
paths:
  - "src/Source191.Cader.Infrastructure/Terminal/WindowsTerminal*.cs"
  - "src/Source191.Cader.Infrastructure/Terminal/Tab*.cs"
  - "src/Source191.Cader.Infrastructure/Terminal/TerminalConsole.cs"
  - "src/Source191.Cader.Infrastructure/Terminal/ConsoleRecovery.cs"
  - "**/*WindowsTerminal*.cs"
  - "**/UiAutomationTabs*.cs"
  - "**/TabShade*.cs"
  - "**/TabTitle*.cs"
  - "**/TerminalTab*.cs"
  - "**/TerminalWindow*.cs"
  - "**/TabRegistration*.cs"
  - "**/TabScripts*.cs"
  - "**/TabEscapes*.cs"
  - "**/DialogTabTitle*.cs"
  - "**/SessionTabs*.cs"
  - "tools/ReadmeScene/SceneHost.cs"
  - "tools/ReadmeScene/SceneProcessRunner.cs"
  - "tools/ReadmeScene/*Window*.cs"
  - "tools/New-ReadmeScreenshot.ps1"
---

# Windows Terminal facts

The Windows process facts are in `windows-processes.md` the ShellExecute facts in `shell-execute.md` and the fragment and Terminal's settings in `terminal-settings.md`. The probes and measurements behind these are in `docs\verified-facts\windows.md`.

## Tabs (verified 2026-10-24, Windows Terminal 1.25)

- **Finding a tab:** [`wt.exe`](https://learn.microsoft.com/windows/terminal/command-line-arguments) focuses tabs only by index and cannot list them. Windows [UI Automation](https://learn.microsoft.com/windows/win32/winauto/entry-uiauto-win32) can: a `WindowsTerminal.exe` window's tab items carry the titles as names and support `SelectionItemPattern`, which is how Enter switches to an open tab (`UiAutomationTabs`).
- **`Interop.UIAutomationClient`** (ComImport-only, net35) builds clean on net11.0 (14 November 2026) and works from a pool thread; one shared client selected a tab repeatedly (16 November 2026, 1.25.3131.0).
- **Glyph titles:** a working session's tab can read `◐ <name>` (Claude Code's spinner), so `Domain\TabTitle.Shows` accepts the name alone or one glyph and a space before it (16 November 2026, 0.22.0-preview.34).
- **Semicolons:** `wt.exe` splits its command line on every `;`, even inside a quoted argument. `\;` passes a literal one and every other backslash is left as it is, in `--startingDirectory` too; a double quote reaches the title intact (2026-10-28, Windows Terminal 1.25.2733, CLI 2.1.312).
- So `WindowsTerminalArguments` replaces every `;` in its arguments with `\;`, and `SessionName` refuses only a blank name. Titles such as `fix a;b` and `say "hi"` are found by Enter, attached by name and survive rename (2026-10-28, 0.17.0-preview.1).
- **A tab's parents:** a tab shell's chain is `pwsh <- WindowsTerminal <- explorer` (no OpenConsole). `Domain\TerminalTab` walks it (any case, eight steps) for the shell and its terminal; `TabRegistration.OwningTerminal` answers a `Domain\TerminalWindow` (`Owning`, or `Any` while claiming or outside Windows Terminal) that `FocusTabAsync` searches.
- **Which window:** `wt -w 0 new-tab` opens the tab in the most recently used window, so run from a tab of a window opened with `wt -w new` it lands in that window (4 November 2026, 1.25.2733.0). `tools\ReadmeScene` relies on it.
- **Attach tabs close themselves:** `claude attach` exits 0 after a Ctrl+Z detach, a `claude stop` or a `claude rm` from elsewhere (29 October 2026, CLI 2.1.312), so the attach script ends with `if ($LASTEXITCODE -eq 0) { exit }` and the tab closes; its registration goes stale with the shell.
- **Closing a session's tabs:** stop, rename and delete close them through `Application\Actions\SessionTabs` (`EndCleanly` on each claimed shell, every registration forgotten); adopt ends the old tab's shell found before claude ends; Enter reads a registration's liveness at the key.

## Tab colour and titles

- **The unselected shade:** an unselected coloured tab is that colour at alpha 77 of 255 over the tab row, #2E2E2E in the default dark theme ([`Tab.cpp`](https://github.com/microsoft/terminal/blob/v1.25.2733.0/src/cascadia/TerminalApp/Tab.cpp#L2387)), so `Domain\TabShade.Unselected` works out `(colour × 77 + 46 × 178) / 255` per channel (measured 30 October 2026, 1.25.2733.0). A light theme or custom tab row is not followed.
- **Escapes:** a program sets its tab title with OSC 2 and the tab background with OSC 4 on palette entry 264 (`ESC ] 4 ; 264 ; rgb:rr/gg/bb ESC \`); DECAC `ESC [ 2 ; 263 ; 264 , |` resets the tab's colour indices. The colour is ignored for a tab launched with an explicit `--tabColor`.
- **The console's title:** Terminal.Gui writes the top-level's `Title` as OSC 0 on every `Run`, so `Window.Title` and `TerminalConsole` get one value, `ScreenContext.Title` from `Wording.TabTitle` (plain `Cader`), and `TabEscapes` writes title and colour once as the console starts.
- **Dialog titles:** every `Runnable` sets `BorderSettings.TerminalTitle` and writes its own `Title` when it becomes modal, so every dialog calls `Tui\DialogTabTitle.Apply` with its `DialogName`, which clears the flag and writes `Wording.TabTitleDuring` (`Cader (Keys)`) on `IsModalChanged`; the main window writes `Cader` back when it closes.
- **`--suppressApplicationTitle`** blocked OSC 0, 1 and 2 and `SetConsoleTitle` in a probe tab with Cader's exact arguments (16 November 2026, 1.25.3131.0), yet a session's tab once showed Claude's glyph title by a route not reproduced. Claude's own output is the reliable evidence (`claude-code.md`), hence `TabTitle.Shows`.
