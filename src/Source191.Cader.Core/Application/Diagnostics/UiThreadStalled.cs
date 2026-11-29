namespace Source191.Cader.Application.Diagnostics;

/// <summary>A freeze of the UI thread with no marked work since the beat before it, and how long the garbage collector paused the process in that time.</summary>
public sealed record UiThreadStalled(TimeSpan Lateness, TimeSpan Paused) : DiagnosticEvent;