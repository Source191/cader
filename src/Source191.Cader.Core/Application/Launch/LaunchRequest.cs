using Source191.Cader.Domain;

namespace Source191.Cader.Application.Launch;

/// <summary>What the user typed and chose in the wizard, before any rule is applied; the description as typed, blank for none.</summary>
public sealed record LaunchRequest(
    RepositoryChoice Repository,
    string NameText,
    LaunchMode Mode,
    WorktreeBase Base,
    BeforeBranching BeforeBranching,
    string DescriptionText);