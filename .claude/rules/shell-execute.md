---
paths:
  - "**/*Desktop*.cs"
  - "**/FileAssociations*.cs"
  - "**/OpenFileScript*.cs"
  - "**/StartProgramScript*.cs"
  - "test/Source191.Cader.NoisyEditor/**"
  - "**/StartAndForgetShould.cs"
---

# ShellExecute facts

How a file or an editor is opened. The probes are in `docs\verified-facts\windows.md`.

## Opening and starting

- **Opening files:** `IDesktop.OpenAsync` opens a file with its associated application; it throws `NoApplicationException` for a file type with none (never for an address) and `ProgramNotStartedException` when PowerShell or the script fails. The two handlers that open an address catch the latter into `NotOpened`; the others let it reach the screen as `Failed:`.
- **ShellExecute's environment:** [ShellExecute](https://learn.microsoft.com/windows/win32/api/shellapi/nf-shellapi-shellexecutew) (`UseShellExecute = true`, which takes no environment) starts the app with the environment its caller was created with; removing variables from the live process changes nothing (2026-10-25). `cmd /c start` shows a blocking dialog for a missing file.
- So `Desktop.OpenAsync` and `StartAsync` make the call from a short-lived `pwsh` child started through `IProcessRunner` (cleaned like every child), the target as Base64 in its script (`OpenFileScript`). Test it with a file type under `HKCU\Software\Classes` whose handler writes its environment to a file.
- **Editors printing on the console** (#210): a windowed child gets no console of its own, and Electron (so VS Code) attaches to its parent's ([`ELECTRON_NO_ATTACH_CONSOLE`](https://github.com/electron/electron/blob/main/docs/api/environment-variables.md)), so an editor started as the console's child printed over its screen (13 November 2026, .NET 10, `DesktopShould.KeepAStartedProgramsOutputOffTheConsole`).
- **On .NET 11** a windowed child is handed the parent's standard handles instead; the detached starts (`Process.StartAndForget`, `StartDetached`, or each handle set to `File.OpenNullHandle()`) hand it the null device, so it neither writes nor attaches (14 November 2026, runtime 11.0.0, `StartAndForgetShould`).
- So `Desktop.StartAsync` starts the program through ShellExecute from the short-lived cleaned `pwsh` child (`StartProgramScript`, executable and arguments as Base64), whose console is hidden and soon gone; it keeps that child on .NET 11 (upgrade-to-net11's design).
- **Refusals:** in that script `catch [System.ComponentModel.Win32Exception]` catches `Process.Start`'s own refusal, so `$_.Exception.NativeErrorCode` is set: a text file named `.exe` gives 216 and a missing file 2, with no dialog (13 November 2026, pwsh 7.6).
- **An unassociated file type does not fail:** ShellExecute on one returns without an exception and Windows opens its "How do you want to open this file?" picker (1 November 2026, Windows 11 26100.9711). Never run that start to test it again: it opens the picker.
- **Asking first is harmless:** [`AssocQueryString`](https://learn.microsoft.com/windows/win32/api/shlwapi/nf-shlwapi-assocquerystringw) with `ASSOCF_INIT_IGNOREUNKNOWN` (0x400), `ASSOCSTR_PROGID` (20) and no verb answers `0x80070483` for an unassociated extension and S_OK for `.cmd`, `.exe`, `.txt`, `.sln`, `.ps1` and others; an empty extension answers `0x80070057`.
- `ASSOCSTR_COMMAND` and `ASSOCSTR_EXECUTABLE` need the verb `open`. `Desktop.OpenAsync` asks `FileAssociations` for a full file path before starting the `pwsh` child and reports only that exact HRESULT as no application; URLs are never asked about.
