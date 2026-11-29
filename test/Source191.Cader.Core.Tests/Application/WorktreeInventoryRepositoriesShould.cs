using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using System.Globalization;
using static Source191.Cader.Core.Tests.Application.ScriptedGit;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>The repositories a scan found, which the console watches for worktrees coming and going.</summary>
public sealed class WorktreeInventoryRepositoriesShould : IDisposable
{
    private const string Root = @"C:\Users\me\source\repos";

    private readonly FakeFolders folders = new FakeFolders()
        .WithDirectory(Path.Combine(Root, "Northwind.Orders", ".git", "objects"))
        .WithDirectory(Path.Combine(Root, "Northwind.Billing", ".git", "objects"))
        .WithDirectory(Path.Combine(Root, "Northwind.Notes", "docs"));

    private readonly PullRequestCatalogue catalogue = new(new GitCli(new FakeProcessRunner().AnswerAll(new ProcessResult(2, string.Empty, string.Empty)), "git", TimeProvider.System), new FakePullRequests(), new FakeTimeProvider(Fixtures.Noon), new RefreshCounts(new FakeTimeProvider(Fixtures.Noon), new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), [])));

    private const string Orders = @"C:\Users\me\source\repos\Northwind.Orders";
    private const string OtherCommitTime = "2026-10-20T09:00:00+00:00";

    private readonly FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
    private readonly WorktreeInventory inventory;

    public WorktreeInventoryRepositoriesShould()
    {
        inventory = new WorktreeInventory(new GitCli(processes, "git", TimeProvider.System), folders, TestSettings.Current(Root), catalogue, new OriginPruner(new GitCli(processes, "git", TimeProvider.System), new FakeTimeProvider(Fixtures.Noon), new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), [])), new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), []));
    }

    [Fact]
    public void KnowNoRepositoryBeforeTheFirstScan()
    {
        inventory.Repositories.ShouldBeEmpty();
    }

    [Fact]
    public async Task KnowTheRepositoriesTheLatestScanFound()
    {
        await inventory.ScanAsync([], CancellationToken.None);

        inventory.Repositories.ShouldBe([FolderPath.From(Path.Combine(Root, "Northwind.Billing")), FolderPath.From(Path.Combine(Root, "Northwind.Orders"))]);
    }

    private async Task<WorktreeRow> FixWorktreeAfterScanAsync(string listing)
    {
        folders.WithDirectory(Path.Combine(Root, "Northwind.Orders-fix-123"));
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(Orders) && request.Arguments.Contains("--porcelain"), new ProcessResult(0, listing, string.Empty));
        processes.Answer(request => request.Arguments[0] == "rev-list", new ProcessResult(0, "0\n", string.Empty));
        processes.Answer(request => request.Arguments[0] == "log", new ProcessResult(0, OtherCommitTime + "\n", string.Empty));

        return (await inventory.ScanAsync([], CancellationToken.None)).Single();
    }

    private int LogRuns => processes.CapturedRequests.Count(request => request.Arguments[0] == "log");

    [Fact]
    public async Task TakeAWorktreesLastCommitFromItsBranchTip()
    {
        processes.AnswerBranches(Orders, Local("main", "refs/remotes/origin/main"), Local("fix-123", "refs/remotes/origin/fix-123"));

        WorktreeRow row = await FixWorktreeAfterScanAsync(MainOnMainAndFix123InItsWorktree);

        row.LastCommitAt.ShouldBe(new LastCommit.Made(DateTimeOffset.Parse(TipAt, CultureInfo.InvariantCulture)));
        LogRuns.ShouldBe(0);
    }

    [Fact]
    public async Task ReadTheLastCommitOfADetachedHead()
    {
        processes.AnswerBranches(Orders, Local("main", "refs/remotes/origin/main"));

        WorktreeRow row = await FixWorktreeAfterScanAsync(MainOnMainAndFix123InItsWorktree.Replace("branch refs/heads/fix-123", "detached", StringComparison.Ordinal));

        row.LastCommitAt.ShouldBe(new LastCommit.Made(DateTimeOffset.Parse(OtherCommitTime, CultureInfo.InvariantCulture)));
        LogRuns.ShouldBe(1);
    }

    [Fact]
    public async Task ReadTheLastCommitWhenTheBranchListingFailed()
    {
        processes.Answer(request => request.Arguments.Count > 0 && request.Arguments[0] == "for-each-ref", new ProcessResult(128, string.Empty, "fatal: bad object"));

        WorktreeRow row = await FixWorktreeAfterScanAsync(MainOnMainAndFix123InItsWorktree);

        row.LastCommitAt.ShouldBe(new LastCommit.Made(DateTimeOffset.Parse(OtherCommitTime, CultureInfo.InvariantCulture)));
        LogRuns.ShouldBe(1);
    }

    public void Dispose()
    {
        catalogue.Dispose();
    }
}