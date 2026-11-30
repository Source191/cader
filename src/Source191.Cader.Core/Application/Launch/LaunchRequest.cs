using Source191.Cader.Domain;

namespace Source191.Cader.Application.Launch;

/// <summary>What the user typed and chose in the wizard, before any rule is applied.</summary>
public sealed record LaunchRequest(
    RepositoryChoice Repository,
    string NameText,
    LaunchMode Mode,
    WorktreeBase Base,
    string OpeningPromptText,
    BeforeBranching BeforeBranching)
{
    /// <summary>The description as typed, blank for none; cader here asks for none.</summary>
    public string DescriptionText { get; init; } = string.Empty;
}