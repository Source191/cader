using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;

namespace Source191.Cader.Application.Actions;

/// <summary>What starting the wizard's session did, including its tab and whether its base was brought up to date first.</summary>
public closed record StartSessionOutcome : Outcome
{
    public sealed record StartedAndOpened(string Name, JobId JobId, OpenTabOutcome Tab, BaseUpdate Update) : StartSessionOutcome;

    /// <summary>A Claude tab was opened in the directory so the trust prompt can be accepted; with a saved draft it then starts the named session itself.</summary>
    public sealed record NotTrusted(FolderPath Directory, string Name, SavedDraft Draft) : StartSessionOutcome;

    /// <summary>The start failed; with a saved draft, the next n offers what was typed.</summary>
    public sealed record Failed(string Message, SavedDraft Draft) : StartSessionOutcome;
}