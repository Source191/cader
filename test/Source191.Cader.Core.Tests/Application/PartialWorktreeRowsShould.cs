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
}
