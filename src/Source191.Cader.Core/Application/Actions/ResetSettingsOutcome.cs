using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;

namespace Source191.Cader.Application.Actions;

/// <summary>The setting, or every one, is at its default and saved.</summary>
public sealed record ResetSettingsOutcome(ResetTarget Target) : Outcome;