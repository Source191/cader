namespace Source191.Cader.Application.Diagnostics;

/// <summary>
/// Where a recorded failure happened: a tab's load or detail read, an effect run off the UI thread, the update check, the start's What's new,
/// a background task nothing awaited, the crash that ended the console, or reading Claude Code's trust records as the wizard opened.
/// </summary>
public enum FailureSite
{
    Load,
    Effect,
    UpdateCheck,
    WhatsNew,
    BackgroundTask,
    Crash,
    TrustRecords,
    TabProfileDecision,
    TidyUp,
}