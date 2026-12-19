using Source191.Cader.Application.Views;

namespace Source191.Cader.Application;

/// <summary>The rows of the latest finished Worktrees scan, held for the tidy-up dialog, which either tab may open.</summary>
public sealed class LatestWorktrees
{
    private readonly SharedSnapshot<WorktreeScan> scan = new(new WorktreeScan.NotScannedYet());

    public WorktreeScan Value => scan.Value;

    public void Publish(IReadOnlyList<WorktreeRow> rows) => scan.Replace(new WorktreeScan.Scanned(rows));
}