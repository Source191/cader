namespace Source191.Cader.Application.Actions;

/// <summary>How many of each kind of line a tidy-up removed; a worktree's branch and sessions go with it, counted as the worktree.</summary>
public sealed record TidyCounts(int Worktrees, int Branches, int Folders, int Sessions)
{
    public static TidyCounts None { get; } = new(0, 0, 0, 0);
}