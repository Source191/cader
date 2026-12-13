namespace Source191.Cader.Domain;

/// <summary>Why a tidy-up line cannot be ticked: work that only force removes, or something that is never removed.</summary>
public closed record TidyBlock
{
    public sealed record Changes(int Count) : TidyBlock;

    public sealed record CommitsAtRisk(int Count) : TidyBlock;

    /// <summary>A leftover folder's files, counted up to <see cref="WorktreeRemovalFacts.LeftoverFileLimit"/>; AtLeast when the count reached it.</summary>
    public sealed record LeftoverFiles(int Count, bool AtLeast) : TidyBlock;

    public sealed record Locked : TidyBlock;

    public sealed record RunningSession(ListedName Name) : TidyBlock;

    /// <summary>Git could not list the worktree's ignored files, so nothing shows that none would be lost.</summary>
    public sealed record IgnoredFilesNotRead : TidyBlock;
}
