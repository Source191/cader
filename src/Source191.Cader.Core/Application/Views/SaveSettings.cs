using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>What a setting's dialog settles on: write the one setting its scope edits to config.json and use it from now on.</summary>
public sealed record SaveSettings(Settings Settings, SettingsScope Scope) : ViewEffect;