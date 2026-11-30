namespace Source191.Cader.Application.Views;

/// <summary>Put a setting, or every one, back to its default, once the question was answered.</summary>
public sealed record ResetSettings(ResetTarget Target) : ViewEffect;