using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>What the dialog does after a reduce: nothing, start fetching a repository's base early, open a tab to trust a folder, start the plan, or close.</summary>
public closed record WizardEffect
{
    /// <summary>Nothing: the dialog pushes the new state back to its controls.</summary>
    public sealed record None : WizardEffect;

    /// <summary>Start fetching origin's default branch in the repository now, and push the state back as for <see cref="None"/>.</summary>
    public sealed record Prefetch(FolderPath Repository) : WizardEffect;

    /// <summary>Open a Claude Code tab in the folder for its trust prompt without waiting, keep the wizard open and read trust again until it is accepted.</summary>
    public sealed record OpenTrustTab(FolderPath Folder) : WizardEffect;

    public sealed record Launch(LaunchPlan Plan) : WizardEffect;

    public sealed record Close : WizardEffect;
}