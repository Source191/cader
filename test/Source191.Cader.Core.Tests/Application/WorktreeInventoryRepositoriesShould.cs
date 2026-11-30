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
    private const string Billing = @"C:\Users\me\source\repos\Northwind.Billing";

    private readonly FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly StaleRepositories stale = new();
    private readonly RecordedProgress<ScanProgress> reports = new();
    private readonly WorktreeInventory inventory;

    public WorktreeInventoryRepositoriesShould()
    {
        inventory = new WorktreeInventory(new GitCli(processes, "git", TimeProvider.System), folders, TestSettings.Current(Root), catalogue, new OriginPruner(new GitCli(processes, "git", TimeProvider.System), new FakeTimeProvider(Fixtures.Noon), new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), [])), stale, clock, new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), []));
    }

    [Fact]
    public async Task ReuseAnUnchangedRepositorysLayout()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        IReadOnlyList<WorktreeRow> first = await inventory.ScanAsync(reports, CancellationToken.None);
        int before = processes.CapturedRequests.Count;

        IReadOnlyList<WorktreeRow> second = await inventory.ScanAsync(reports, CancellationToken.None);

        processes.CapturedRequests.Skip(before).ShouldNotContain(request => request.WorkingDirectory == new WorkingFolder.At(Orders), "no worktree listing, branch listing, origin's default or unused branch count");
        second.Select(GitFacts).ShouldBe(first.Select(GitFacts));
    }

    /// <summary>What a row takes from git, leaving out its pull request, which the catalogue may answer between two scans.</summary>
    private static (FolderPath Path, Head Head, WorktreeHealth Health, int DirtyFiles, int UnpushedCommits, LastCommit LastCommitAt) GitFacts(WorktreeRow row)
    {
        return (row.Path, row.Head, row.Health, row.DirtyFiles, row.UnpushedCommits, row.LastCommitAt);
    }

    [Fact]
    public async Task StillReadEachLiveWorktreesCounts()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        await inventory.ScanAsync(reports, CancellationToken.None);
        int before = processes.CapturedRequests.Count;
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(Fix123) && request.Arguments[0] == "status", new ProcessResult(0, " M Orders.cs\n M Billing.cs\n", string.Empty));

        IReadOnlyList<WorktreeRow> second = await inventory.ScanAsync(reports, CancellationToken.None);

        processes.CapturedRequests.Skip(before).Where(request => request.WorkingDirectory == new WorkingFolder.At(Fix123)).Select(request => request.Arguments[0]).ShouldBe(["status", "rev-list"], ignoreOrder: true);
        second.Single(row => row.Path == FolderPath.From(Fix123)).DirtyFiles.ShouldBe(2);
    }

    [Fact]
    public async Task ReadAStaleRepositoryAgain()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        ScriptBillingWithMainAlone();
        await inventory.ScanAsync(reports, CancellationToken.None);
        int before = processes.CapturedRequests.Count;

        stale.Mark(FolderPath.From(Orders));
        await inventory.ScanAsync(reports, CancellationToken.None);

        LayoutReadsSince(before).ShouldBe([Orders, Orders]);
    }

    [Fact]
    public async Task ReadALayoutFiveMinutesOldAgain()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        ScriptBillingWithMainAlone();
        await inventory.ScanAsync(reports, CancellationToken.None);
        clock.Advance(TimeSpan.FromMinutes(5) - TimeSpan.FromSeconds(1));
        int before = processes.CapturedRequests.Count;

        await inventory.ScanAsync(reports, CancellationToken.None);
        IReadOnlyList<string> nearlyFiveMinutes = LayoutReadsSince(before);
        clock.Advance(TimeSpan.FromSeconds(1));
        int atFive = processes.CapturedRequests.Count;
        await inventory.ScanAsync(reports, CancellationToken.None);

        nearlyFiveMinutes.ShouldBeEmpty("a rescan that reused a layout leaves its age counted from its read");
        LayoutReadsSince(atFive).ShouldBe([Billing, Billing, Orders, Orders], ignoreOrder: true);
    }

    [Fact]
    public async Task ReadEveryRepositoryWhenAllAreMarked()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        ScriptBillingWithMainAlone();
        await inventory.ScanAsync(reports, CancellationToken.None);
        int before = processes.CapturedRequests.Count;

        stale.MarkEvery();
        await inventory.ScanAsync(reports, CancellationToken.None);

        LayoutReadsSince(before).ShouldBe([Billing, Billing, Orders, Orders], ignoreOrder: true);
    }

    [Fact]
    public async Task ReadAgainARepositoryWhoseBranchListingFailed()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        ScriptBillingWithMainAlone();
        processes.AnswerInTurn(request => request.WorkingDirectory == new WorkingFolder.At(Orders) && request.Arguments[0] == "for-each-ref", new ProcessResult(128, string.Empty, "fatal: bad object"), new ProcessResult(0, Local("main", "refs/remotes/origin/main") + Local("fix-123", "refs/remotes/origin/fix-123") + Local("spike-refunds", string.Empty), string.Empty));
        await inventory.ScanAsync(reports, CancellationToken.None);
        int before = processes.CapturedRequests.Count;

        IReadOnlyList<WorktreeRow> second = await inventory.ScanAsync(reports, CancellationToken.None);

        LayoutReadsSince(before).ShouldBe([Orders, Orders], "a failed read is never kept");
        second.ShouldContain(row => row.Health.Kind == WorktreeHealthKind.Branch && row.Head == new Head.OnBranch(BranchName.From("spike-refunds")));
    }

    [Fact]
    public async Task ReadAgainARepositoryWhoseWorktreeListingFailed()
    {
        ScriptBillingWithMainAlone();
        processes.AnswerInTurn(request => request.WorkingDirectory == new WorkingFolder.At(Orders) && request.Arguments.Contains("--porcelain"), new ProcessResult(128, string.Empty, "fatal: not a git repository"), new ProcessResult(0, MainOnMainAndFix123InItsWorktree, string.Empty));
        folders.WithDirectory(Fix123).WithFile(Path.Combine(Fix123, ".git"));
        await inventory.ScanAsync(reports, CancellationToken.None);
        int before = processes.CapturedRequests.Count;

        IReadOnlyList<WorktreeRow> second = await inventory.ScanAsync(reports, CancellationToken.None);

        LayoutReadsSince(before).ShouldContain(Orders);
        second.ShouldContain(row => row.Path == FolderPath.From(Fix123) && row.Health.Kind == WorktreeHealthKind.Ok);
    }

    [Fact]
    public async Task KeepAChangeHeardDuringAScanForTheNext()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        ScriptBillingWithMainAlone();
        HeldRuns runs = new(request => IsListingOf(request, Orders));
        runs.Attach(processes);
        Task<IReadOnlyList<WorktreeRow>> scan = inventory.ScanAsync(reports, CancellationToken.None);
        await runs.WhenStarted(request => IsListingOf(request, Orders), 1).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        stale.Mark(FolderPath.From(Orders));
        runs.OpenAll();
        await scan;
        int before = processes.CapturedRequests.Count;
        await inventory.ScanAsync(reports, CancellationToken.None);

        LayoutReadsSince(before).ShouldBe([Orders, Orders], "the change may have come after the listing was read");
    }

    [Fact]
    public async Task KeepTheLaterScansLayoutWhenAnEarlierScanEndsLast()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        ScriptBillingWithMainAlone();
        // Answered in the order the listings end: the reload's, begun after the removal, first; then the earlier scan's, begun before it.
        processes.AnswerInTurn(request => IsListingOf(request, Orders), new ProcessResult(0, "worktree C:/Users/me/source/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n", string.Empty), new ProcessResult(0, MainOnMainAndFix123InItsWorktree, string.Empty));
        int listings = 0;
        HeldRuns runs = new(request => IsListingOf(request, Orders) && Interlocked.Increment(ref listings) == 1);
        runs.Attach(processes);
        Task<IReadOnlyList<WorktreeRow>> earlier = inventory.ScanAsync(reports, CancellationToken.None);
        await runs.WhenStarted(request => IsListingOf(request, Orders), 1).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        // The worktree is removed and the reload after the removal reads every repository while the earlier scan still waits.
        folders.DeleteTree(Fix123);
        stale.MarkEvery();
        IReadOnlyList<WorktreeRow> reload = await inventory.ScanAsync(reports, CancellationToken.None);
        runs.OpenAll();
        await earlier;
        int before = processes.CapturedRequests.Count;
        IReadOnlyList<WorktreeRow> next = await inventory.ScanAsync(reports, CancellationToken.None);

        reload.ShouldNotContain(row => row.Path == FolderPath.From(Fix123));
        next.ShouldNotContain(row => row.Path == FolderPath.From(Fix123), "the earlier scan's listing, read before the removal, never replaces the reload's");
        LayoutReadsSince(before).ShouldBeEmpty();
    }

    [Fact]
    public async Task ReportTheRowsOfEachPrefixReadInNameOrder()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        ScriptBillingWithAnUnusedBranch();
        HeldRuns runs = new(request => request.WorkingDirectory != new WorkingFolder.At(Billing));
        runs.Attach(processes);
        Task<IReadOnlyList<WorktreeRow>> scan = inventory.ScanAsync(reports, CancellationToken.None);

        await reports.WhenReported(report => report.Read == 1).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        runs.OpenAll();
        IReadOnlyList<WorktreeRow> rows = await scan;

        reports.Reports.Select(Described).ShouldBe(["0 of 2:", $"1 of 2: {BillingBranch}", $"2 of 2: {BillingBranch}, {Fix123}, {OrdersBranch}"]);
        reports.Reports[^1].Rows.Select(row => (GitFacts(row), row.Flag)).ShouldBe(rows.Select(row => (GitFacts(row), row.Flag)), "a prefix's rows are the finished scan's, flags included");
    }

    [Fact]
    public async Task ReportNoRowsWhileTheFirstRepositoryIsUnread()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        ScriptBillingWithAnUnusedBranch();
        HeldRuns runs = new(request => request.WorkingDirectory == new WorkingFolder.At(Billing));
        runs.Attach(processes);
        Task<IReadOnlyList<WorktreeRow>> scan = inventory.ScanAsync(reports, CancellationToken.None);

        await reports.WhenReported(report => report.Read == 1).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        runs.OpenAll();
        await scan;

        reports.Reports.Select(Described).ShouldBe(["0 of 2:", "1 of 2:", $"2 of 2: {BillingBranch}, {Fix123}, {OrdersBranch}"], "Northwind.Orders' rows wait for Northwind.Billing, before it by name");
    }

    [Fact]
    public async Task ReportNothingWhenOneRepositoryIsReadAgain()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        ScriptBillingWithAnUnusedBranch();
        await inventory.ScanAsync(reports, CancellationToken.None);
        int first = reports.Reports.Count;

        stale.Mark(FolderPath.From(Orders));
        await inventory.ScanAsync(reports, CancellationToken.None);
        int afterOne = reports.Reports.Count;
        await inventory.ScanEveryRepositoryAsync(reports, CancellationToken.None);

        first.ShouldBeGreaterThan(0, "the first scan reads both repositories");
        afterOne.ShouldBe(first, "a rescan reading one repository again is over too soon to follow");
        IReadOnlyList<ScanProgress> everything = [.. reports.Reports.Skip(afterOne)];
        (everything[0].Read, everything[0].ToRead).ShouldBe((0, 2));
        (everything[^1].Read, everything[^1].ToRead).ShouldBe((2, 2));
    }

    private const string BillingBranch = @"C:\Users\me\source\repos\Northwind.Billing\spike-invoices";
    private const string OrdersBranch = @"C:\Users\me\source\repos\Northwind.Orders\spike-refunds";

    /// <summary>A report's counts and its rows, a branch row named by its repository and branch.</summary>
    private static string Described(ScanProgress report)
    {
        IEnumerable<string> rows = report.Rows.Select(row => row.Placement is Placement.NoFolder && row.Head is Head.OnBranch on ? Path.Combine(row.Path.Value, on.Branch.Value) : row.Path.Value);

        return $"{report.Read} of {report.ToRead}: {string.Join(", ", rows)}".TrimEnd();
    }

    /// <summary>Northwind.Billing with main in its main checkout and spike-invoices checked out nowhere.</summary>
    private void ScriptBillingWithAnUnusedBranch()
    {
        processes.AnswerBranches(Billing, Local("main", "refs/remotes/origin/main"), Local("spike-invoices", string.Empty));
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(Billing) && request.Arguments.Contains("--porcelain"), new ProcessResult(0, "worktree C:/Users/me/source/repos/Northwind.Billing\nHEAD c\nbranch refs/heads/main\n", string.Empty));
    }

    /// <summary>The repository of each worktree or branch listing run since that many runs, in the order they started.</summary>
    private List<string> LayoutReadsSince(int before)
    {
        return [.. processes.CapturedRequests.Skip(before).Where(request => request.Arguments[0] is "worktree" or "for-each-ref").Select(request => request.WorkingDirectory is WorkingFolder.At at ? at.Path : string.Empty)];
    }

    /// <summary>Northwind.Billing with main in its main checkout and no other branch.</summary>
    private void ScriptBillingWithMainAlone()
    {
        processes.AnswerBranches(Billing, Local("main", "refs/remotes/origin/main"));
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(Billing) && request.Arguments.Contains("--porcelain"), new ProcessResult(0, "worktree C:/Users/me/source/repos/Northwind.Billing\nHEAD c\nbranch refs/heads/main\n", string.Empty));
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
        await inventory.ScanAsync(reports, CancellationToken.None);

        inventory.Repositories.ShouldBe([FolderPath.From(Path.Combine(Root, "Northwind.Billing")), FolderPath.From(Path.Combine(Root, "Northwind.Orders"))]);
    }

    private async Task<WorktreeRow> FixWorktreeAfterScanAsync(string listing)
    {
        folders.WithDirectory(Path.Combine(Root, "Northwind.Orders-fix-123"));
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(Orders) && request.Arguments.Contains("--porcelain"), new ProcessResult(0, listing, string.Empty));
        processes.Answer(request => request.Arguments[0] == "rev-list", new ProcessResult(0, "0\n", string.Empty));
        processes.Answer(request => request.Arguments[0] == "log", new ProcessResult(0, OtherCommitTime + "\n", string.Empty));

        return (await inventory.ScanAsync(reports, CancellationToken.None)).Single();
    }

    private int LogRuns => processes.CapturedRequests.Count(request => request.Arguments[0] == "log");

    [Fact]
    public async Task TakeAWorktreesLastCommitFromItsBranchTip()
    {
        processes.AnswerBranches(Orders, Local("main", "refs/remotes/origin/main", tipAt: "2026-10-01T09:00:00+00:00"), Local("fix-123", "refs/remotes/origin/fix-123"));

        WorktreeRow row = await FixWorktreeAfterScanAsync(MainOnMainAndFix123InItsWorktree);

        row.LastCommitAt.ShouldBe(new LastCommit.Made(DateTimeOffset.Parse(TipAt, CultureInfo.InvariantCulture)), "fix-123's tip, not main's");
        LogRuns.ShouldBe(0);
    }

    [Fact]
    public async Task KeepTheFolderOfAWorktreeGitCannotCount()
    {
        processes.Answer(request => request.Arguments[0] == "status", new ProcessResult(128, string.Empty, "fatal: not a git repository"));

        WorktreeRow row = await FixWorktreeAfterScanAsync(MainOnMainAndFix123InItsWorktree);

        row.ShouldSatisfyAllConditions(
            () => row.FolderExists.ShouldBeTrue(),
            () => row.DirtyFiles.ShouldBe(0),
            () => row.LastCommitAt.ShouldBe(new LastCommit.Unknown()));
    }

    [Fact]
    public async Task EndAScanWhoseProgressFailsOnlyOnceEveryReadHasEnded()
    {
        ScriptOrdersWithFix123AndAnUnusedBranch();
        ScriptBillingWithMainAlone();
        HeldRuns runs = new(request => IsListingOf(request, Billing));
        runs.Attach(processes);

        Task<IReadOnlyList<WorktreeRow>> scan = inventory.ScanAsync(new RefusingProgress(), CancellationToken.None);
        Task first;
        try
        {
            await runs.WhenStarted(request => IsListingOf(request, Billing), 1).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            first = await Task.WhenAny(scan, Task.Delay(TimeSpan.FromMilliseconds(250), TestContext.Current.CancellationToken));
        }
        finally
        {
            runs.OpenAll();
        }

        first.ShouldNotBeSameAs(scan, "Northwind.Billing's listing still holds a slot");
        await Should.ThrowAsync<InvalidOperationException>(() => scan);
    }

    /// <summary>A tab that has gone: every report throws.</summary>
    private sealed class RefusingProgress : IProgress<ScanProgress>
    {
        public void Report(ScanProgress value)
        {
            throw new InvalidOperationException("The tab has closed.");
        }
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

        IReadOnlyList<WorktreeRow> scanned = await inventory.ScanAsync(reports, CancellationToken.None);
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