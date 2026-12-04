using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;

namespace Source191.Cader.Application.Actions;

/// <summary>What starting the wizard's session did, including its tab and whether its base was brought up to date first.</summary>
public closed record StartSessionOutcome : Outcome
{
    public sealed record StartedAndOpened(string Name, JobId JobId, OpenTabOutcome Tab, BaseUpdate Update) : StartSessionOutcome;

    /// <summary>Claude Code does not trust the directory yet, so nothing started and no tab was opened.</summary>
    public sealed record NotTrusted(FolderPath Directory) : StartSessionOutcome;

    public sealed record Failed(string Message) : StartSessionOutcome;
}