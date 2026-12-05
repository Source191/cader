using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;
using static Source191.Cader.Core.Tests.Application.Actions.WorktreeTestData;

namespace Source191.Cader.Core.Tests.Application;

public sealed class PartialWorktreeRowsShould
{
    private readonly RecordedProgress<ViewInput> tab = new();

    [Fact]
    public async Task HoldTheRowsUntilTheFirstListingReturns()
    {
        TaskCompletionSource<IReadOnlyList<Session>> listing = new(TaskCreationOptions.RunContinuationsAsynchronously);
        PartialWorktreeRows partial = new(listing.Task, tab);

        partial.Report(new ScanProgress([Row(WorktreeHealthKind.Ok)], 1, 2));
        listing.SetResult([]);
        await tab.WhenReported(report => report is WorktreeRowsPartial { Rows.Count: 1 }).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        tab.Reports.Cast<WorktreeRowsPartial>().Select(report => (report.Rows.Count, report.Count)).ShouldBe([(0, new ScanCount(1, 2)), (1, new ScanCount(1, 2))]);
    }

    [Fact]
    public void ReportNothingWhenTheListingReturnsBeforeAnyRowIsRead()
    {
        _ = new PartialWorktreeRows(Task.FromResult<IReadOnlyList<Session>>([]), tab);

        tab.Reports.ShouldBeEmpty("there are no held rows to show");
    }

    [Fact]
    public void MarkRowsReportedAfterTheListingWithItsSessions()
    {
        SessionId id = SessionId.From("81cdb0f9-0000-4000-8000-000000000001");
        Session session = new Session.Interactive(id, Listed.As("fix-123"), FolderPath.From(Worktree), Fixtures.Noon, DisplayState.Working, ProcessId: 4242);
        PartialWorktreeRows partial = new(Task.FromResult<IReadOnlyList<Session>>([session]), tab);

        partial.Report(new ScanProgress([Row(WorktreeHealthKind.Ok)], 1, 2));

        tab.Reports.Cast<WorktreeRowsPartial>().Single().Rows.Single().Session.ShouldBe(new WorktreeSession.Running(id, Listed.As("fix-123")));
    }
}