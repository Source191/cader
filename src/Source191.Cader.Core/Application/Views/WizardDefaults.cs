using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>The choices the wizard opened with, from the settings, which discarding the last draft puts back.</summary>
public sealed record WizardDefaults(LaunchMode Mode, WorktreeBase Base, BeforeBranching BeforeBranching);