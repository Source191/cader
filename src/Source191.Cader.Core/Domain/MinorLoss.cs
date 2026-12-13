namespace Source191.Cader.Domain;

/// <summary>Something a tidy-up line loses that the user may accept by ticking it.</summary>
public closed record MinorLoss
{
    /// <summary>The stopped sessions in the worktree, deleted before it; Claude Code keeps their conversations.</summary>
    public sealed record StoppedSessions(SessionNames Names) : MinorLoss;

    /// <summary>Files git ignores outside the build output folders, such as a local .env.</summary>
    public sealed record IgnoredFiles(int Count) : MinorLoss;

    /// <summary>It merged or was committed to less than <see cref="TidyRules.FinishedFor"/> ago, so it may still be in use.</summary>
    public sealed record FinishedRecently : MinorLoss;
}