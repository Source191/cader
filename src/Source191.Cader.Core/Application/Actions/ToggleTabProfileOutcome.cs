using Source191.Cader.Application.Effects;

namespace Source191.Cader.Application.Actions;

/// <summary>Session and trust tabs now run the PowerShell profile, or skip it, and that is saved.</summary>
public sealed record ToggleTabProfileOutcome(bool On) : Outcome;