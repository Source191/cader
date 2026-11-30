---
paths:
  - "src/Source191.Cader.Infrastructure/Diagnostics/**"
  - "src/Source191.Cader.Core/Application/Diagnostics/**"
  - "src/Source191.Cader.Core/Application/Reporting/**"
  - "**/*DiagnosticLog*.cs"
  - "**/*Privacy*.cs"
---

# Diagnostics

What Cader records, and what it never does.

## The log and the counts

- **The log:** `Application\Diagnostics` holds one `DiagnosticLog`, the latest 500 events in memory, each also written to `%LOCALAPPDATA%\Cader\cader.log` by `Adapters\Diagnostics\DiagnosticFile` while the `diagnosticLog` setting is on (its `DiagnosticLogSwitch` asked on every line), rolling to `cader.log.1` at 10 MiB. `CrashRecorder` writes `last-crash.log`.
- **The counts:** `ProcessCounts` (`RecordedProcessRunner` records a program that cannot start once per command and folder, the folder only an in-memory key), `RefreshCounts`, `StallCounts` (a freeze line names the longest mark as a `CodeName` and a duration, and the GC pause), the draws and `OwnProcessMeter`, in one `PerformanceCounts`, written every 10 minutes by `PeriodicCounts` and at exit (`docs\performance-monitoring.md`).
- **Clearing:** the log files are deleted only by `IDiagnosticLogFiles.Clear` (`DiagnosticLogFiles`), which takes no path and deletes only `cader.log` then `cader.log.1` at the path it was built with (`SharedParts`: `%LOCALAPPDATA%\Cader`; `SceneHost`: its scene folder). A file another program holds open is kept and counted.
- Only `ClearDiagnosticLogHandler` calls it, after `d` and its confirmation, recording `DiagnosticLogCleared` (files, bytes and files kept, never a path).
- **A new fact** is a new `DiagnosticEvent` case of numbers, durations, versions, enums, `CodeName` (only from a `Type` or `MethodBase`), `ExceptionSummary` (types, a `Win32Exception`'s error number and frames, never the message) or `ChildCommand` (words from `ChildCommandWords` only); `DiagnosticEventsShould` enforces it.
- **Privacy:** `DiagnosticsPrivacyShould` runs the daily flows over Northwind fixtures and fails on any fixture value in the output. Never log an effect's `ToString()`, an exception's message, program output or anything typed.
- **The rendered lines** (`DiagnosticLine`) are the one text outside `Wording`, a maintainer's format. Each line (file, crash file, problem report) carries Cader's own process id after its UTC time (`Environment.ProcessId`), the one id a line may hold, so Cader processes sharing `cader.log` can be told apart.
- **Terminal.Gui's logger** is `TerminalGuiBridge`, which keeps only the level, the code name of the raising method and an exception summary, Warning and above, because its messages can quote typed or pasted input.
