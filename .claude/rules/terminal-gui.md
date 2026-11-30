---
paths:
  - "src/Source191.Cader.Tui/**"
  - "tools/HeadlessTerminal/**"
  - "tools/ReadmeScene/**"
---

# Terminal.Gui 2.6.0 facts

Each fact names the date and version it was checked on; a 2.5.0 fact in code the v2.5.0...v2.6.0 compare leaves unchanged still holds. "Read" means read from the assembly decompiled with ilspycmd; "observed" means seen in a throwaway program in the headless terminal. The evidence and the compare are in `docs\verified-facts\terminal-gui.md`. Focus, dialogs and pickers are in `terminal-gui-dialogs.md`; drawing, tabs, tables and tooltips in `terminal-gui-drawing.md`.

## Basics

- **On 2.6.0 and .NET 11** (PR #386, 0.22.0-preview.54): it ships only a `net10.0` library and runs on `net11.0` unchanged; the suite, smoke and hand-off checks passed (run 45052211647) and the facts 2.6.0's changes touch were re-checked on 22 November 2026.
- **Instance API:** `Application.Create().Init()`, `app.Run(window)`, `app.RequestStop`, `app.Invoke`, `app.AddTimeout`; set `app.Driver.Force16Colors = false` or the palette collapses to 16 colours.
- **Never block the UI thread** on an awaited call (`GetResult()`): `app.Run` installs `MainLoopSyncContext` for its loop and restores the caller's after (read, 2.6.0), so the continuation deadlocks. The hand-off check was built because of it.
- **`app.InvokeAsync`** (2.6.0) returns a task carrying the callback's exception, optionally owned by a `SessionToken` (`app.Run` returns none). Use it where a pool thread awaits the UI thread's answer; none does, so Cader keeps `app.Invoke`.
- **Obsolete but used:** `TextView` (pragma CS0618) is the wrapping box. `OptionSelector` replaces RadioGroup. Rows take colours from `TableView.Style.RowColorGetter`.
- **Logging** (read, 15 November 2026): `Logging.Warning` and its siblings put the caller only inside the message text, with `EventId` 0; `Logging.PushLogger` sets a logger per async flow (tests use it), so `TerminalGuiBridge` reads the raising method from the call stack.

## Keys and input

- **Printable keys:** `KeyMapping.TryFrom` reads a printable character with `key.AsRune`; `KeyMappingShould` pins the keys the reducers use (the named keys, F5 among them, `d`, `D`, space, `<`, `/`, `?`, and nothing for Ctrl, Alt, F1, Tab or a rune outside the basic plane).
- **`Key.TryGetPrintableRune`** is not swapped in: its agreement with `AsRune` for Alt, AltGr and Ctrl chords is untried in Windows Terminal (2 November 2026; the spike is in the evidence).
- **Typing from outside:** `WriteConsoleInputW` KEY_EVENT records into the program's console input are read as typed keys, focused or not (observed 4 November 2026, `tools\ReadmeScene`).
