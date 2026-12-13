using Source191.Cader.Application.Views;

namespace Source191.Cader.Application;

/// <summary>The Worktrees tab's latest scan: none has finished yet, or the rows it found, with their sessions.</summary>
public closed record WorktreeScan
{
    public sealed record NotScannedYet : WorktreeScan;

    public sealed record Scanned(IReadOnlyList<WorktreeRow> Rows) : WorktreeScan;
}