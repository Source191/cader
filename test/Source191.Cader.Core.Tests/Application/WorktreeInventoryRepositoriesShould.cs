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

    private const string Fix123 = @"C:\Users\me\source\repos\Northwind.Orders-fix-123";

    private readonly FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly StaleRepositories stale = new();
    private readonly WorktreeInventory inventory;

    public WorktreeInventoryRepositoriesShould()
    {
        inventory = new WorktreeInventory(new GitCli(processes, "git", TimeProvider.System), folders, TestSettings.Current(Root), catalogue, new OriginPruner(new GitCli(processes, "git", TimeProvider.System), new FakeTimeProvider(Fixtures.Noon), new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), [])), stale, clock, new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), []));
    }

    [Fact]
    public async Task ReuseAnUnchangedRepositorysLayout()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        IReadOnlyList<WorktreeRow> first = await inventory.ScanAsync(CancellationToken.None);
        int before = processes.CapturedRequests.Count;

        IReadOnlyList<WorktreeRow> second = await inventory.ScanAsync(CancellationToken.None);

        processes.CapturedRequests.Skip(before).ShouldNotContain(request => request.WorkingDirectory == new WorkingFolder.At(Orders), "no worktree listing, branch listing, origin's default or unused branch count");
        second.ShouldBe(first);
    }

    [Fact]
    public async Task StillReadEachLiveWorktreesCounts()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        await inventory.ScanAsync(CancellationToken.None);
        int before = processes.CapturedRequests.Count;
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(Fix123) && request.Arguments[0] == "status", new ProcessResult(0, " M Orders.cs\n M Billing.cs\n", string.Empty));

        IReadOnlyList<WorktreeRow> second = await inventory.ScanAsync(CancellationToken.None);

        processes.CapturedRequests.Skip(before).Where(request => request.WorkingDirectory == new WorkingFolder.At(Fix123)).Select(request => request.Arguments[0]).ShouldBe(["status", "rev-list"], ignoreOrder: true);
        second.Single(row => row.Path == FolderPath.From(Fix123)).DirtyFiles.ShouldBe(2);
    }

    /// <summary>Northwind.Orders with main in its main checkout, fix-123 in its own worktree, and spike-refunds checked out nowhere.</summary>
    private void ScriptOrdersWithFix123AndAnUnusedBranch()
    {
        folders.WithDirectory(Fix123).WithFile(Path.Combine(Fix123, ".git"));
        processes.AnswerBranches(Orders, Local("main", "refs/remotes/origin/main"), Local("fix-123", "refs/remotes/origin/fix-123"), Local("spike-refunds", string.Empty));
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(Orders) && request.Arguments.Contains("--porcelain"), new ProcessResult(0, MainOnMainAndFix123InItsWorktree, string.Empty));
        processes.Answer(request => request.Arguments[0] == "rev-list", new ProcessResult(0, "1\n", string.Empty));
        processes.Answer(request => request.Arguments[0] == "symbolic-ref", new ProcessResult(0, "origin/main\n", string.Empty));
    }

    [Fact]
    public void KnowNoRepositoryBeforeTheFirstScan()
    {
        inventory.Repositories.ShouldBeEmpty();
    }

    [Fact]
    public async Task KnowTheRepositoriesTheLatestScanFound()
    {
        await inventory.ScanAsync(CancellationToken.None);

        inventory.Repositories.ShouldBe([FolderPath.From(Path.Combine(Root, "Northwind.Billing")), FolderPath.From(Path.Combine(Root, "Northwind.Orders"))]);
    }

    private async Task<WorktreeRow> FixWorktreeAfterScanAsync(string listing)
    {
        folders.WithDirectory(Path.Combine(Root, "Northwind.Orders-fix-123"));
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(Orders) && request.Arguments.Contains("--porcelain"), new ProcessResult(0, listing, string.Empty));
        processes.Answer(request => request.Arguments[0] == "rev-list", new ProcessResult(0, "0\n", string.Empty));
        processes.Answer(request => request.Arguments[0] == "log", new ProcessResult(0, OtherCommitTime + "\n", string.Empty));

        return (await inventory.ScanAsync(CancellationToken.None)).Single();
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

    [Fact]
    public async Task MarkSessionsOnceTheyArrive()
    {
        processes.AnswerBranches(Orders, Local("main", "refs/remotes/origin/main"), Local("fix-123", "refs/remotes/origin/fix-123"), Local("spike-refunds", string.Empty));
        folders.WithDirectory(Path.Combine(Root, "Northwind.Orders-fix-123"));
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(Orders) && request.Arguments.Contains("--porcelain"), new ProcessResult(0, MainOnMainAndFix123InItsWorktree, string.Empty));
        processes.Answer(request => request.Arguments[0] == "rev-list", new ProcessResult(0, "0\n", string.Empty));
        Session inWorktree = new Session.Interactive(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), Listed.As("fix-tests"), FolderPath.From(Path.Combine(Root, "Northwind.Orders-fix-123", "src")), Fixtures.Noon, DisplayState.Working, ProcessId: 4242);
        Session inMainCheckout = new Session.Interactive(SessionId.From("81cdb0f9-0000-4000-8000-000000000002"), Listed.As("orders"), FolderPath.From(Orders), Fixtures.Noon, DisplayState.Working, ProcessId: 4343);

        IReadOnlyList<WorktreeRow> scanned = await inventory.ScanAsync(CancellationToken.None);
        IReadOnlyList<WorktreeRow> marked = WorktreeInventory.WithSessions(scanned, [inMainCheckout, inWorktree]);

        scanned.ShouldAllBe(row => row.Session == new WorktreeSession.None(), "the scan reads git alone");
        marked.Select(row => (row.Path.Value, row.Session)).ShouldBe([
            (Path.Combine(Root, "Northwind.Orders-fix-123"), new WorktreeSession.Running(inWorktree.SessionId, Listed.As("fix-tests"))),
            (Orders, new WorktreeSession.None()),
        ], "a branch row's path is its repository, so the main checkout's session is not the branch's");
    }

    public void Dispose()
    {
        catalogue.Dispose();
    }
}