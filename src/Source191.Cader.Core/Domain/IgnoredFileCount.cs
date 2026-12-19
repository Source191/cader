namespace Source191.Cader.Domain;

/// <summary>How many of a worktree's ignored files lie outside build output, or that git could not list them, which proves nothing about what would be lost.</summary>
public closed record IgnoredFileCount
{
    public static readonly IgnoredFileCount None = new Counted(0);

    public sealed record Counted(int Count) : IgnoredFileCount;

    public sealed record NotRead : IgnoredFileCount;
}