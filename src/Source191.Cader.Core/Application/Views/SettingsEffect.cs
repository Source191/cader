using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>What the dialog does after a reduce: nothing, save these settings, or close unchanged.</summary>
public closed record SettingsEffect
{
    /// <summary>Nothing: the dialog pushes the new state back to its controls.</summary>
    public sealed record None : SettingsEffect;

    public sealed record Save(Settings Settings) : SettingsEffect;

    /// <summary>Ask whether to save a changed refresh interval; the dialog answers <see cref="SettingsInput.Confirmed"/> or stays as it is.</summary>
    public sealed record Confirm(Settings Settings, IReadOnlyList<RefreshChange> Changes) : SettingsEffect;

    public sealed record Close : SettingsEffect;
}