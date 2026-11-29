namespace Source191.Cader.Domain;

/// <summary>Whether git has a worktree locked, and with what reason: empty when the lock was given none.</summary>
public closed record WorktreeLock
{
    public sealed record Unlocked : WorktreeLock;

    public sealed record Locked(string Reason) : WorktreeLock;
}