using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;

namespace Source191.Cader.Application.Actions;

/// <summary>A tab was opened in the folder for Claude Code's trust prompt.</summary>
public sealed record OpenTrustTabOutcome(string FolderName, TrustReturn Return) : Outcome;