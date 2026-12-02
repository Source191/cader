using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Launch;

/// <summary>
/// What the launch service will do: where the session starts, under what name, and whether a worktree is made first
/// (<see cref="LaunchPlace"/>), and what is done before a new worktree branches from origin's default branch.
/// </summary>
public sealed record LaunchPlan(
    FolderPath Directory,
    SessionName Name,
    LaunchPlace Place,
    WorktreeBase Base,
    OpeningPrompt OpeningPrompt,
    RepositoryChoice Repository,
    BeforeBranching BeforeBranching)
{
    /// <summary>What the session is said to be for, kept once it has started.</summary>
    public OptionalDescription Description { get; init; } = new OptionalDescription.None();

    /// <summary>The draft the wizard showed when Start was pressed, forgotten when this launch's own draft is saved.</summary>
    public PriorDraft ReplacesDraft { get; init; } = new PriorDraft.None();

    /// <summary>The draft this launch is kept as until its session starts; a worktree, new or reused, is read back as a new worktree.</summary>
    public LaunchDraft Draft(DraftId id, DateTimeOffset savedAt) => new(
        id,
        Repository.Path,
        Directory,
        Name.Value,
        Description switch
        {
            OptionalDescription.Given given => given.Description.Value,
            OptionalDescription.None => string.Empty,
        },
        OpeningPrompt switch
        {
            OpeningPrompt.Text text => text.Words,
            OpeningPrompt.None => string.Empty,
        },
        Place switch
        {
            LaunchPlace.CurrentBranch => LaunchMode.CurrentBranch,
            LaunchPlace.NewWorktree or LaunchPlace.ExistingWorktree => LaunchMode.NewWorktree,
        },
        Base,
        BeforeBranching,
        savedAt);
}