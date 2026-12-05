using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;

namespace Source191.Cader.Application.Actions;

/// <summary>What starting the wizard's session did, including its tab and whether its base was brought up to date first.</summary>
public closed record StartSessionOutcome : Outcome
{
    public sealed record StartedAndOpened(string Name, JobId JobId, OpenTabOutcome Tab, BaseUpdate Update) : StartSessionOutcome;

    /// <summary>Started, but Windows Terminal refused its tab: the session runs, so a retry must not start another.</summary>
    public sealed record StartedWithoutATab(string Name, JobId JobId, BaseUpdate Update) : StartSessionOutcome;

    /// <summary>Claude Code does not trust the repository yet, so nothing started and no tab was opened; a worktree made for the session inherits the repository's trust, so the repository is what to trust.</summary>
    public sealed record NotTrusted(string Name, FolderPath Repository) : StartSessionOutcome;

    public sealed record Failed(string Message) : StartSessionOutcome;
}