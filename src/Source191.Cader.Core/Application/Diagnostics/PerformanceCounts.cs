namespace Source191.Cader.Application.Diagnostics;

/// <summary>
/// Every count the console keeps rather than logs: the child programs, the refresh parts, the UI thread's stalls, how long the console's draws take and a reading of what
/// Cader holds now, written together to the log's sinks (every 10 minutes and at exit) and to the crash file.
/// </summary>
public sealed record PerformanceCounts(ProcessCounts Processes, RefreshCounts Refreshes, StallCounts Stalls, DurationSample Draws, OwnProcessMeter Own);