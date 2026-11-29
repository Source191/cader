## Context

See proposal.md, Why. `ConsoleComposition.RunAsync` starts `launch.Claude.VersionAsync` with a five-second timeout, loads the settings, reads the accounts (`AccountCatalogue.LoadAsync`, which reads the login less often since `fewer-background-polls`), works out the install kind and update channel, builds the dispatcher, then awaits the version, records `Started` with it and builds the screen context (`HeaderSettingsRow` takes a `ClaudeCodeVersion`; `ProblemReports` takes the `Started`). The Sessions tab's first listing and the first worktrees scan both start in the frame's `StartRefreshing`, after `app.Init`; the scan reads git at once and waits for the first listing only to mark sessions (`ConsoleLoads.ScanWorktreesAsync` over `LatestSessions.SessionsAsync`). The header is drawn only when the frame changes (`FrameChanged` calls `ShowSettings`, which skips rows it has drawn).

## Decisions

### 1. The version remembered by the executable's stamp

The record (`Ports\ClaudeVersionRecord`, `None` or `Remembered(FileStamp Executable, string Version)`) holds the executable's length and last write time (UTC) and the version text, never the path, so it is not personal; `JsonFileStore` keeps it as `claude-version.json` behind `Ports\IClaudeVersionRecords`, and reads a file missing a value, or naming a version that is not one, as no record. `IFolders.TryStampOf` reads the stamp (`Ports\FileStamp`). `Application\ClaudeVersionMemory.RecallAsync` reads the stamp and the record: a match answers a `ClaudeVersionWatch` over the remembered version at once and runs no process; a mismatch, no record or no stamp starts `claude --version` on a pool thread and answers a watch over it, and a version printed is written to the record with the stamp read before it. Why the stamp: an update replaces the executable, which changes its size or write time, and reading the stamp costs no process.

Alternative considered: draw first and always read the version; rejected because it still spawns a 2-second process on every start for a value that rarely changes.

### 2. A header that updates once, however late

`HeaderSettingsRow` reads the version from the `ClaudeVersionWatch` at each call. The watch holds the read's task: `Current` answers `ClaudeCodeVersion.BeingRead` until it completes, then the version judged by `ClaudeCodeSupport.Check`, and unknown for a read that failed; `WithinAsync(TimeSpan, TimeProvider)` answers the report once the read completes, or `NotRead` when it has not within that time. The read is started with no five-second cancellation (the child program time limit still ends it), so a slow cold start still reaches the header. The header is drawn only when the frame changes, so the refresh ticker, which already redraws the frame for a new launch step, also redraws it when `ScreenContext.ClaudeVersion` answers a version other than the one drawn: at most a tick after the read answers, and never again after that.

`Application\Diagnostics\StartFacts` holds the start facts: until recorded they carry no Claude version, so a problem report built in the first seconds never waits; `RecordAsync` records `Started` once, with the version the watch answers within five seconds (`StartFacts.StartUpTime`), so it is recorded at once for a remembered version and never held back longer than today. `ProblemReports` reads the current facts at each report. `cader here`, which shows no version, records its facts at once with none (`StartFacts.Record`). The console does not wait for the start record as it closes: a quit within five seconds of a slow cold start leaves the log without it, which a problem report never needs.

Why: the bug hunt's two cold starts both took over five seconds, and a version given up on stayed unknown until the next start (first proposed as `guard-overlapping-actions`' design 8).

### 3. The first listing before the screen

`LatestSessions.StartFirst(CancellationToken)` starts the listing on a pool thread and keeps its task; the next `ListAsync`, the Sessions tab's first load, takes that task instead of starting its own, and the reservation in `RunningLoads` covers it as today. The first scan's wait for the first listing (`SessionsAsync`) is released by it as by any listing. The composition calls it once `LaunchParts` has found Claude Code, the settings have been read (so the log file sees the run when Diagnostic log is on) and the version has been recalled, before the accounts, the update check and the screen are built, so the listing runs while they are. The README scene (`tools\ReadmeScene`) starts its listing the same way but still awaits its version, so its captures always show one.

## Risks / Trade-offs

- [Claude Code updates itself while Cader runs] → the remembered version is for the next start; the header shows what was read at start, as today.
- [The state file is corrupt or names a value out of shape] → `JsonFileStore` reads it as corrupt, which answers no record, so the version is read as on a first start.
- [The record cannot be written] → the watch answers unknown for a read whose write failed, as for any failed read, and the next start reads the version again.
