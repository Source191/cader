using Source191.Cader.Application.Effects;

namespace Source191.Cader.Application.Actions;

/// <summary>A tab was opened in the folder for Claude Code's trust prompt.</summary>
public sealed record OpenTrustTabOutcome(string FolderName) : Outcome;