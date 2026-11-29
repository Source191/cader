using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>
/// A worktrees scan's progress as the tab's inputs: each report's count at once, and its rows only once the first sessions
/// listing has returned, marked with that listing's sessions, so no row ever shows the sessions from before it. The rows
/// held meanwhile are reported as the listing returns. Reports from the scan and the listing's return are put in order
/// behind one lock, so the tab never sees an older report after a newer one.
/// </summary>
public sealed class PartialWorktreeRows : IProgress<ScanProgress>
{
    private readonly Lock gate = new();
    private readonly IProgress<ViewInput> tab;
    private ScanProgress latest = new([], 0, 0);
    private IReadOnlyList<Session> sessions = [];
    private bool listed;

    public PartialWorktreeRows(Task<IReadOnlyList<Session>> firstListing, IProgress<ViewInput> tab)
    {
        this.tab = tab;
        _ = ReportOnceListedAsync(firstListing);
    }

    public void Report(ScanProgress value)
    {
        lock (gate)
        {
            latest = value;
            tab.Report(InputFor(value));
        }
    }

    private async Task ReportOnceListedAsync(Task<IReadOnlyList<Session>> firstListing)
    {
        IReadOnlyList<Session> listing = await firstListing;
        lock (gate)
        {
            sessions = listing;
            listed = true;
            if (latest.Rows.Count > 0)
            {
                tab.Report(InputFor(latest));
            }
        }
    }

    private WorktreeRowsPartial InputFor(ScanProgress value) => new(listed ? WorktreeInventory.WithSessions(value.Rows, sessions) : [], new ScanCount(value.Read, value.ToRead));
}
