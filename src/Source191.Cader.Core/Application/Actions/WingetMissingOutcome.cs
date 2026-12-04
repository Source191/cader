using Source191.Cader.Application.Effects;
using Source191.Cader.Domain;

namespace Source191.Cader.Application.Actions;

/// <summary>winget is not on the PATH, so no update tab was opened and the console stays; the release page has the zip.</summary>
public sealed record WingetMissingOutcome(ReleaseVersion Newest) : Outcome;