using Source191.Cader.Adapters.Files;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Adapters.Processes;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>Scans real repositories under a throwaway root with the real git.</summary>
[Trait("Category", "Integration")]
public sealed class WorktreeInventoryShould : IDisposable
{
    // The same noon as Core.Tests' Fixtures.Noon, which this project cannot reach.
    private static readonly DateTimeOffset Noon = new(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);

    private readonly TemporaryGitRoot root = new();

    /// <summary>A folder that is not a root, for repositories the scan must never be asked about.</summary>
    private readonly TemporaryGitRoot outside = new();

    private readonly FakePullRequests hosts = new();
    private readonly RecordedProgress<ScanProgress> reports = new();
    private readonly FakeProcessRunner remotes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, "https://github.com/northwind/Northwind.Orders.git", string.Empty));
    private readonly PullRequestCatalogue catalogue;

    public WorktreeInventoryShould()
    {
        // The origin comes from a fake: a real git still running in the folder in the background would stop Dispose deleting it.
        catalogue = new PullRequestCatalogue(new GitCli(remotes, "git", TimeProvider.System), hosts, TimeProvider.System, new RefreshCounts(TimeProvider.System, new DiagnosticLog(TimeProvider.System, [])));
    }

    private WorktreeInventory Inventory => new(new GitCli(new ProcessRunner(TimeSpan.FromMinutes(1)), "git", TimeProvider.System), new Folders(), TestSettings.Current(TestSettings.For([root.Path], root.WorktreeRoot)), catalogue, new OriginPruner(new GitCli(remotes, "git", TimeProvider.System), TimeProvider.System, new DiagnosticLog(TimeProvider.System, [])), new StaleRepositories(), TimeProvider.System, new DiagnosticLog(TimeProvider.System, []));

    [Fact]
    public async Task CarryEachRowsPullRequest()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        await root.AddSiblingWorktreeAsync(repository, "fix-1");
        PullRequest open = new(PullRequestHost.GitHub, 7, new Uri("https://github.com/northwind/Northwind.Orders/pull/7"), PullRequestState.Open, Noon, new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded());
        hosts.Answer(new RemoteRepository.GitHub("northwind", "Northwind.Orders"), new PullRequestListing.Listed([new BranchPullRequest(BranchName.From("fix-1"), open)]));

        // Held, so the lookup the scan starts and never awaits cannot land before the scan reads its rows.
        hosts.Hold();
        WorktreeRow first = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();
        hosts.Release();
        await catalogue.RefreshStaleAsync([(FolderPath.From(repository), BranchName.From("fix-1"))]);
        WorktreeRow second = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        first.PullRequest.ShouldBe(new PullRequestLookup.Missing(PullRequestGap.Looking));
        second.PullRequest.ShouldBe(new PullRequestLookup.Found(open));
        hosts.Calls.Count.ShouldBe(1);
        remotes.CapturedRequests.ShouldAllBe(request => request.WorkingDirectory == new WorkingFolder.At(repository));
    }

    [Fact]
    public async Task FlagAReusedBranchAsHavingNoPullRequest()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        await root.AddSiblingWorktreeAsync(repository, "c-status");
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        PullRequest merged = new(PullRequestHost.GitHub, 371, new Uri("https://github.com/northwind/Northwind.Orders/pull/371"), PullRequestState.Merged, now.AddDays(-2), new HeadCommit.NotRecorded(), new RecordedTime.At(now.AddDays(-1)));
        hosts.Answer(new RemoteRepository.GitHub("northwind", "Northwind.Orders"), new PullRequestListing.Listed([new BranchPullRequest(BranchName.From("c-status"), merged)]));
        remotes.Answer(request => request.Arguments is ["reflog", ..], new ProcessResult(0, $"c-status@{{{now.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture)}}}\tbranch: Created from origin/main\n", string.Empty));

        await catalogue.RefreshStaleAsync([(FolderPath.From(repository), BranchName.From("c-status"))]);
        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.PullRequest.ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest), "#371 merged before this c-status was created");
        row.Flag.ShouldBe(BranchFlagKind.NoPullRequest);
    }

    [Fact]
    public async Task ListAnEmptyFolderUnderTheWorktreeRootAsEmpty()
    {
        await root.CreateRepositoryAsync("Northwind.Orders");
        string leftover = Path.Combine(root.WorktreeRoot, "Northwind.Orders-fix-123");
        Directory.CreateDirectory(leftover);

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Path.Value.ShouldBe(leftover);
        row.Health.Kind.ShouldBe(WorktreeHealthKind.Empty);
        row.OwnerExists.ShouldBeFalse();
    }

    [Fact]
    public async Task LookUpOnlyTheRepositoriesAndBranchesWithRows()
    {
        string orders = await root.CreateRepositoryAsync("Northwind.Orders");
        string billing = await root.CreateRepositoryAsync("Northwind.Billing");
        string[] idles = ["Northwind.Sales", "Northwind.Shipping", "Northwind.Catalogue"];
        foreach (string idle in idles)
        {
            await root.CreateRepositoryAsync(idle);
        }

        await root.AddSiblingWorktreeAsync(orders, "fix-1");
        await root.AddSiblingWorktreeAsync(billing, "fix-2");
        await root.GitAsync(orders, "worktree", "add", "--detach", $"{orders}-spike", "main");

        await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken);
        await hosts.WhenCalledAsync(2).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        hosts.Listings.Select(listing => listing.Checkout).ShouldBe([FolderPath.From(orders), FolderPath.From(billing)], ignoreOrder: true);
        remotes.CapturedRequests.Where(request => request.Arguments is ["reflog", ..]).Select(request => request.Arguments[^1]).ShouldBe(["refs/heads/fix-1", "refs/heads/fix-2"], ignoreOrder: true);
    }

    [Fact]
    public async Task ListTheLinkedWorktreesOfEveryRepositoryUnderTheRoots()
    {
        string first = await root.CreateRepositoryAsync("Northwind.First");
        string second = await root.CreateRepositoryAsync("Northwind.Second");
        string firstWorktree = await root.AddSiblingWorktreeAsync(first, "fix-1");
        string secondWorktree = await root.AddSiblingWorktreeAsync(second, "fix-2");

        IReadOnlyList<WorktreeRow> rows = await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken);

        rows.Select(row => (row.RepositoryName, row.Path, row.Head, row.Health.Kind)).ShouldBe(
        [
            ("Northwind.First", FolderPath.From(firstWorktree), new Head.OnBranch(BranchName.From("fix-1")), WorktreeHealthKind.Ok),
            ("Northwind.Second", FolderPath.From(secondWorktree), new Head.OnBranch(BranchName.From("fix-2")), WorktreeHealthKind.Ok),
        ]);
    }

    [Fact]
    public async Task ReadAWorktreeOnADetachedHeadAsDetached()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string worktree = $"{repository}-spike";
        await root.GitAsync(repository, "worktree", "add", "--detach", worktree, "main");

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Path.ShouldBe(FolderPath.From(worktree));
        row.Head.ShouldBe(new Head.Detached());
        row.PullRequest.ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoBranch));
    }

    [Fact]
    public async Task ListWorktreesInBothPlacements()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string beside = await root.AddSiblingWorktreeAsync(repository, "fix-1");
        string under = await root.AddWorktreeUnderTheWorktreeRootAsync(repository, "fix-2");

        IReadOnlyList<WorktreeRow> rows = await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken);

        rows.Select(row => (row.Path, row.Health.Kind)).ShouldBe([(FolderPath.From(beside), WorktreeHealthKind.Ok), (FolderPath.From(under), WorktreeHealthKind.Ok)], ignoreOrder: true);
    }

    [Fact]
    public async Task ReportAFolderUnderClaudeWorktreesThatGitNoLongerListsAsAnOrphan()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string orphan = Path.Combine(repository, ".claude", "worktrees", "fix-service-tests");
        Directory.CreateDirectory(orphan);
        await File.WriteAllTextAsync(Path.Combine(orphan, "Program.cs"), "// left behind", TestContext.Current.CancellationToken);

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Path.Value.ShouldBe(orphan);
        row.RepositoryName.ShouldBe("Northwind.Orders");
        row.Health.Kind.ShouldBe(WorktreeHealthKind.Orphan);
        row.LeftoverFileCount.ShouldBe(1);
    }

    [Fact]
    public async Task RefuseToTreatALiveWorktreeUnderClaudeWorktreesAsAnOrphan()
    {
        string orders = await root.CreateRepositoryAsync("Northwind.Orders");
        string ledger = await outside.CreateRepositoryAsync("Northwind.Ledger");
        string worktree = Path.Combine(orders, ".claude", "worktrees", "spike");
        await outside.GitAsync(ledger, "worktree", "add", "-q", worktree, "-b", "spike", "main");

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Path.Value.ShouldBe(worktree);
        row.Health.ShouldBe(new WorktreeHealth(WorktreeHealthKind.Elsewhere, new HealthReason.RepositoryOutsideRoots(FolderPath.From(ledger))));
        RemovalDecision.For(row.Facts(), forced: true).ShouldBe(new RemovalDecision.Refused(new RemovalReason.RepositoryOutsideRoots(), CanBeForced: false));
    }

    [Fact]
    public async Task ListAWorktreeOfALaterRepositoryUnderClaudeWorktreesOnce()
    {
        string orders = await root.CreateRepositoryAsync("Northwind.Orders");
        string payments = await root.CreateRepositoryAsync("Northwind.Payments");
        string worktree = Path.Combine(orders, ".claude", "worktrees", "pay");
        await root.GitAsync(payments, "worktree", "add", "-q", worktree, "-b", "pay", "main");

        IReadOnlyList<WorktreeRow> rows = await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken);

        rows.Where(row => row.Path.Value == worktree).Select(row => (row.RepositoryName, row.Health.Kind)).ShouldBe([("Northwind.Payments", WorktreeHealthKind.Ok)]);
    }

    [Fact]
    public async Task ReportACopiedWorktreeFolderUnderClaudeWorktreesAsAnOrphan()
    {
        string orders = await root.CreateRepositoryAsync("Northwind.Orders");
        string worktree = Path.Combine(orders, ".claude", "worktrees", "fix-1");
        string copy = Path.Combine(orders, ".claude", "worktrees", "fix-1-copy");
        await root.GitAsync(orders, "worktree", "add", "-q", worktree, "-b", "fix-1", "main");
        Directory.CreateDirectory(copy);
        File.Copy(Path.Combine(worktree, ".git"), Path.Combine(copy, ".git"));

        IReadOnlyList<WorktreeRow> rows = await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken);

        rows.Where(row => row.Path.Value.StartsWith(Path.Combine(orders, ".claude"), StringComparison.OrdinalIgnoreCase)).Select(row => (row.Path.Value, row.Health.Kind))
            .ShouldBe([(worktree, WorktreeHealthKind.Ok), (copy, WorktreeHealthKind.Orphan)], ignoreOrder: true);
    }

    [Fact]
    public async Task StopCountingLeftoverFilesAtTheLimit()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string orphan = Path.Combine(repository, ".claude", "worktrees", "fix-service-tests", "node_modules");
        Directory.CreateDirectory(orphan);
        foreach (int number in Enumerable.Range(1, WorktreeRemovalFacts.LeftoverFileLimit + 5))
        {
            await File.WriteAllTextAsync(Path.Combine(orphan, $"{number}.js"), string.Empty, TestContext.Current.CancellationToken);
        }

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.LeftoverFileCount.ShouldBe(WorktreeRemovalFacts.LeftoverFileLimit);
    }

    [Fact]
    public async Task ReportASiblingWhoseRepositoryHasGoneAsBrokenWithNoOwnerToPrune()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Retired");
        string worktree = await root.AddSiblingWorktreeAsync(repository, "republish");
        TemporaryGitRoot.DeleteTree(repository);

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Path.Value.ShouldBe(worktree);
        row.RepositoryName.ShouldBe("Northwind.Retired");
        row.Health.Kind.ShouldBe(WorktreeHealthKind.Broken);
        row.OwnerExists.ShouldBeFalse();
        row.Head.ShouldBe(new Head.Unknown());
    }

    [Fact]
    public async Task ReportARegistrationWhoseFolderWasDeletedAsBrokenWithAnOwnerToPrune()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string worktree = await root.AddSiblingWorktreeAsync(repository, "fix-1");
        TemporaryGitRoot.DeleteTree(worktree);

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Path.Value.ShouldBe(worktree);
        row.Health.Kind.ShouldBe(WorktreeHealthKind.Broken);
        row.OwnerExists.ShouldBeTrue();
        row.DirtyFiles.ShouldBe(0);
    }

    [Fact]
    public async Task CountAPrunableWorktreeWhoseFolderExistsAsALeftover()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string worktree = await root.AddSiblingWorktreeAsync(repository, "fix-1");
        await File.WriteAllTextAsync(Path.Combine(worktree, "notes.txt"), "work", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(worktree, "draft.txt"), "work", TestContext.Current.CancellationToken);
        File.Delete(Path.Combine(worktree, ".git"));

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Path.Value.ShouldBe(worktree);
        row.Health.ShouldBe(new WorktreeHealth(WorktreeHealthKind.Broken, new HealthReason.GitFileGone()));
        row.FolderExists.ShouldBeTrue();
        row.LeftoverFileCount.ShouldBe(3, "the two new files and the checked-out README");
    }

    [Fact]
    public async Task ShowAWorktreeOfABareRepositoryAsElsewhere()
    {
        string source = await outside.CreateRepositoryAsync("Northwind.Source");
        string bare = Path.Combine(outside.Path, "Northwind.Ledger.git");
        await outside.GitAsync(outside.Path, "clone", "-q", "--bare", source, bare);
        string worktree = Path.Combine(root.WorktreeRoot, "Northwind.Ledger-spike");
        await outside.GitAsync(bare, "worktree", "add", "-q", worktree, "-b", "spike", "main");

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Path.Value.ShouldBe(worktree);
        row.Health.ShouldBe(new WorktreeHealth(WorktreeHealthKind.Elsewhere, new HealthReason.RepositoryOutsideRoots(FolderPath.From(bare))));
        row.RepositoryName.ShouldBe("Northwind.Ledger.git");
    }

    [Fact]
    public async Task ShowACheckoutWithASeparateGitDirectoryAsElsewhere()
    {
        string gitDirectory = Path.Combine(outside.Path, "gitdirs", "Northwind.Ledger");
        string checkout = Path.Combine(root.Path, "Northwind.Ledger");
        Directory.CreateDirectory(Path.Combine(outside.Path, "gitdirs"));
        await outside.GitAsync(outside.Path, "init", "-q", "-b", "main", "--separate-git-dir", gitDirectory, checkout);

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Path.Value.ShouldBe(checkout);
        row.Health.ShouldBe(new WorktreeHealth(WorktreeHealthKind.Elsewhere, new HealthReason.RepositoryOutsideRoots(FolderPath.From(gitDirectory))));
    }

    [Fact]
    public async Task ReadARelativeGitdirFromTheGitFilesFolder()
    {
        string repository = await outside.CreateRepositoryAsync("Northwind.Ledger");
        string worktree = Path.Combine(root.WorktreeRoot, "Northwind.Ledger-spike");
        await outside.GitAsync(repository, "worktree", "add", "-q", "--relative-paths", worktree, "-b", "spike", "main");
        (await File.ReadAllTextAsync(Path.Combine(worktree, ".git"), TestContext.Current.CancellationToken)).ShouldStartWith("gitdir: ..");

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Health.ShouldBe(new WorktreeHealth(WorktreeHealthKind.Elsewhere, new HealthReason.RepositoryOutsideRoots(FolderPath.From(repository))));
        row.RepositoryName.ShouldBe("Northwind.Ledger");
    }

    [Fact]
    public async Task ReportEmptyLeftoverFoldersDirectlyUnderARoot()
    {
        Directory.CreateDirectory(Path.Combine(root.Path, "Northwind.Orders.worktrees"));
        Directory.CreateDirectory(Path.Combine(root.Path, "Archive.worktrees"));
        Directory.CreateDirectory(Path.Combine(root.Path, "just-a-folder"));

        IReadOnlyList<WorktreeRow> rows = await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken);

        rows.Select(row => (row.Path.Name, row.Health.Kind)).ShouldBe(
        [
            ("Archive.worktrees", WorktreeHealthKind.Empty),
            ("Northwind.Orders.worktrees", WorktreeHealthKind.Empty),
        ]);
    }

    [Fact]
    public async Task MarkALockedWorktreeWithItsReason()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string worktree = await root.AddSiblingWorktreeAsync(repository, "fix-1");
        await root.GitAsync(repository, "worktree", "lock", "--reason", "another tool is using it", worktree);

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.Health.ShouldBe(new WorktreeHealth(WorktreeHealthKind.Locked, new HealthReason.Locked("another tool is using it")));
    }

    [Fact]
    public async Task CountTheWorkAtRiskInARegisteredWorktree()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string worktree = await root.AddSiblingWorktreeAsync(repository, "fix-1");
        DateTimeOffset beforeCommit = DateTimeOffset.UtcNow.AddSeconds(-1);
        await root.CommitAFileAsync(worktree, "second.txt");
        foreach (int number in Enumerable.Range(1, 5))
        {
            await File.WriteAllTextAsync(Path.Combine(worktree, $"dirty-{number}.txt"), "x", TestContext.Current.CancellationToken);
        }

        WorktreeRow row = (await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken)).Single();

        row.DirtyFiles.ShouldBe(5);
        row.UnpushedCommits.ShouldBe(2);
        row.LastCommitAt.ShouldBeOfType<LastCommit.Made>().At.ShouldBeInRange(beforeCommit, beforeCommit.AddMinutes(1));
    }

    [Fact]
    public async Task NameTheLiveSessionWorkingInsideAWorktree()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string worktree = await root.AddSiblingWorktreeAsync(repository, "fix-1");
        Session live = SessionIn(Path.Combine(worktree, "src"), "fix-the-tests", processId: 4242);
        Session dead = SessionIn(worktree, "finished-earlier", processId: null);
        Session elsewhere = SessionIn(repository, "main-work", processId: 4343);

        WorktreeRow row = WorktreeInventory.WithSessions(await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken), [elsewhere, dead, live]).Single();

        row.Session.ShouldBe(new WorktreeSession.Running(live.SessionId, Listed.As("fix-the-tests")));
    }

    [Fact]
    public async Task ReportTheSessionIdOfTheLiveSession()
    {
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string worktree = await root.AddSiblingWorktreeAsync(repository, "fix-1");
        Session live = SessionIn(worktree, "fix-tests", processId: 4242);
        Session sameName = SessionIn(repository, "fix-tests", processId: 4343);

        WorktreeRow row = WorktreeInventory.WithSessions(await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken), [sameName, live]).Single();

        row.Session.ShouldBe(new WorktreeSession.Running(live.SessionId, Listed.As("fix-tests")));
    }

    [Fact]
    public async Task KeepScanningWhenOneFolderIsNotAUsableRepository()
    {
        Directory.CreateDirectory(Path.Combine(root.Path, "Corrupt", ".git"));
        string repository = await root.CreateRepositoryAsync("Northwind.Orders");
        string worktree = await root.AddSiblingWorktreeAsync(repository, "fix-1");

        IReadOnlyList<WorktreeRow> rows = await Inventory.ScanAsync(reports, TestContext.Current.CancellationToken);

        rows.Single().Path.Value.ShouldBe(worktree);
    }

    /// <summary>Plain claude running in the folder, or a stopped job there when it has no process.</summary>
    private static Session SessionIn(string directory, string name, int? processId)
    {
        SessionId id = SessionId.From(Guid.NewGuid().ToString());

        return processId is int running
            ? new Session.Interactive(id, Listed.As(name), FolderPath.From(directory), Noon, DisplayState.Idle, running)
            : new Session.Background(id, JobId.From("81cdb0f9"), Listed.As(name), FolderPath.From(directory), Noon, DisplayState.Stopped, new JobProcess.None());
    }

    public void Dispose()
    {
        catalogue.Dispose();
        root.Dispose();
        outside.Dispose();
    }
}