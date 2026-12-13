using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class SessionRowEnricherShould : IDisposable
{
    private readonly FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(128, string.Empty, "fatal: not a git repository"));
    private readonly FakeProcessRegistry registry = new();
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);

    private readonly FakeTranscripts transcripts = new();
    private readonly InMemoryState store = new();
    private readonly FakeFolders folders = new();

    private readonly FakeProcessRunner remotes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, "https://github.com/northwind/Northwind.Orders.git\n", string.Empty));
    private readonly FakePullRequests hosts = new();
    private readonly PullRequestCatalogue catalogue;
    private readonly FakeProcessRunner logins = new();
    private readonly AccountCatalogue accounts;

    public SessionRowEnricherShould()
    {
        catalogue = new PullRequestCatalogue(new GitCli(remotes, "git", new FakeTimeProvider(Fixtures.Noon)), hosts, clock, new RefreshCounts(clock, new DiagnosticLog(clock, [])));
        accounts = new AccountCatalogue(new ClaudeCli(logins, @"C:\Users\me\.local\bin\claude.exe"), store, clock);
    }

    private SessionRowEnricher Enricher => new(new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), folders, store, store, registry, clock, transcripts, catalogue, accounts);

    [Fact]
    public async Task CarryEachRowsPullRequest()
    {
        PullRequest open = new(PullRequestHost.GitHub, 123, new Uri("https://github.com/northwind/Northwind.Orders/pull/123"), PullRequestState.Open, Fixtures.Noon, new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded());
        hosts.Answer(new RemoteRepository.GitHub("northwind", "Northwind.Orders"), new PullRequestListing.Listed([new BranchPullRequest(BranchName.From("fix"), open)]));
        AnswerGit(@"C:\repos\Northwind.Orders-fix", root: "C:/repos/Northwind.Orders-fix", commonDir: "C:/repos/Northwind.Orders/.git", branch: "fix");
        Session session = Session(@"C:\repos\Northwind.Orders-fix");
        SessionRowEnricher enricher = Enricher;

        SessionRow first = (await enricher.EnrichAsync([session], CancellationToken.None)).Single();
        await catalogue.RefreshStaleAsync([(FolderPath.From(@"C:\repos\Northwind.Orders"), BranchName.From("fix"))]);
        SessionRow second = (await enricher.EnrichAsync([session], CancellationToken.None)).Single();

        first.PullRequest.ShouldBe(new PullRequestLookup.Missing(PullRequestGap.Looking));
        second.PullRequest.ShouldBe(new PullRequestLookup.Found(open));
        hosts.Calls.Count.ShouldBe(1);
        remotes.CapturedRequests.ShouldAllBe(request => request.WorkingDirectory == new WorkingFolder.At(@"C:\repos\Northwind.Orders"), "the origin and the branch's reflog are read in the main checkout");
    }

    [Fact]
    public async Task ShowNoPullRequestForAReusedBranch()
    {
        PullRequest merged = new(PullRequestHost.GitHub, 371, new Uri("https://github.com/northwind/Northwind.Orders/pull/371"), PullRequestState.Merged, Fixtures.Noon.AddDays(-2), new HeadCommit.NotRecorded(), new RecordedTime.At(Fixtures.Noon.AddDays(-1)));
        hosts.Answer(new RemoteRepository.GitHub("northwind", "Northwind.Orders"), new PullRequestListing.Listed([new BranchPullRequest(BranchName.From("c-status"), merged)]));
        remotes.Answer(request => request.Arguments is ["reflog", ..], new ProcessResult(0, $"c-status@{{{Fixtures.Noon.AddHours(-3).ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture)}}}\tbranch: Created from origin/main\n", string.Empty));
        AnswerGit(@"C:\repos\Northwind.Orders-c-status", root: "C:/repos/Northwind.Orders-c-status", commonDir: "C:/repos/Northwind.Orders/.git", branch: "c-status");
        Session session = Session(@"C:\repos\Northwind.Orders-c-status");

        await catalogue.RefreshStaleAsync([(FolderPath.From(@"C:\repos\Northwind.Orders"), BranchName.From("c-status"))]);
        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.PullRequest.ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest), "#371 merged before this c-status was created");
    }

    [Fact]
    public async Task LookUpEachRowsRepositoryWithItsBranch()
    {
        AnswerGit(@"C:\repos\Northwind.Orders-fix", root: "C:/repos/Northwind.Orders-fix", commonDir: "C:/repos/Northwind.Orders/.git", branch: "fix");
        AnswerGit(@"C:\repos\Northwind.Orders-spike", root: "C:/repos/Northwind.Orders-spike", commonDir: "C:/repos/Northwind.Orders/.git", branch: string.Empty);

        await Enricher.EnrichAsync([Session(@"C:\repos\Northwind.Orders-fix"), Session(@"C:\repos\Northwind.Orders-spike")], CancellationToken.None);
        await hosts.WhenCalledAsync(1).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        hosts.Listings.ShouldBe([(new RemoteRepository.GitHub("northwind", "Northwind.Orders"), FolderPath.From(@"C:\repos\Northwind.Orders"))]);
        remotes.CapturedRequests.Where(request => request.Arguments is ["reflog", ..]).Select(request => request.Arguments[^1]).ShouldBe(["refs/heads/fix"], "a detached head has no branch to look up");
    }

    [Fact]
    public async Task NotWaitForTheLookup()
    {
        hosts.Hold();
        AnswerGit(@"C:\repos\Northwind.Orders", root: "C:/repos/Northwind.Orders", commonDir: "C:/repos/Northwind.Orders/.git", branch: "main");

        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([Session(@"C:\repos\Northwind.Orders")], CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        rows.Single().PullRequest.ShouldBe(new PullRequestLookup.Missing(PullRequestGap.Looking));
        hosts.Release();
    }

    [Fact]
    public async Task CarryTheMemoryOfARunningSessionsProcessTree()
    {
        registry.InTree(100, "claude", 1).Using(100, Fixtures.Noon.AddMinutes(-10), MemorySize.FromMegabytes(296))
            .InTree(200, "cmd", 100).Using(200, Fixtures.Noon.AddMinutes(-9), MemorySize.FromMegabytes(607));
        Session.Background running = Session(@"C:\repos\Northwind.Orders") with { Process = new JobProcess.Running(100) };

        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([running], CancellationToken.None);

        rows.Single().Memory.ShouldBe(new SessionMemory.Measured(MemorySize.FromMegabytes(903)));
    }

    [Fact]
    public void CountTheAutomatedRunsAndAddUpTheMemoryOfTheirTrees()
    {
        registry.InTree(300, "claude", 1).Using(300, Fixtures.Noon.AddSeconds(-20), MemorySize.FromMegabytes(200))
            .InTree(301, "node", 300).Using(301, Fixtures.Noon.AddSeconds(-19), MemorySize.FromMegabytes(15))
            .InTree(400, "claude", 1).Using(400, Fixtures.Noon.AddSeconds(-5), MemorySize.FromMegabytes(216));

        AutomatedRuns runs = Enricher.Measure([Run(300), Run(400)]);

        runs.ShouldBe(new AutomatedRuns(2, MemorySize.FromMegabytes(431)));
    }

    [Fact]
    public void CountARunWhoseProcessHasGoneWithoutItsMemory()
    {
        registry.InTree(400, "claude", 1).Using(400, Fixtures.Noon.AddSeconds(-5), MemorySize.FromMegabytes(216));

        AutomatedRuns runs = Enricher.Measure([Run(400), Run(401)]);

        runs.ShouldBe(new AutomatedRuns(2, MemorySize.FromMegabytes(216)));
    }

    [Fact]
    public void MeasureNoRunsAsNone()
    {
        Enricher.Measure([]).ShouldBe(AutomatedRuns.None);
    }

    [Fact]
    public async Task CarryNothingToMeasureForASessionWithoutAProcessOrWhoseProcessHasGone()
    {
        registry.InTree(100, "claude", 1).Using(100, Fixtures.Noon.AddMinutes(-10), MemorySize.FromMegabytes(296));
        Session.Background stopped = Session(@"C:\repos\Northwind.Orders");
        Session.Background gone = Session(@"C:\repos\Northwind.Orders") with { Process = new JobProcess.Running(101) };
        Session.Interactive terminal = new(SessionId.From("terminal"), Listed.As("plain"), FolderPath.From(@"C:\repos\Northwind.Orders"), Fixtures.Noon, DisplayState.Idle, ProcessId: 100);

        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([stopped, gone, terminal], CancellationToken.None);

        rows[0].Memory.ShouldBe(new SessionMemory.NothingToMeasure());
        rows[1].Memory.ShouldBe(new SessionMemory.NothingToMeasure());
        rows[2].Memory.ShouldBe(new SessionMemory.Measured(MemorySize.FromMegabytes(296)));
    }

    [Fact]
    public async Task TakeOneSnapshotOfTheProcessTablePerRefresh()
    {
        registry.InTree(100, "claude", 1).Using(100, Fixtures.Noon, MemorySize.FromMegabytes(1)).InTree(101, "claude", 1).Using(101, Fixtures.Noon, MemorySize.FromMegabytes(2));
        Session.Background first = Session(@"C:\repos\Northwind.Orders") with { Process = new JobProcess.Running(100) };
        Session.Background second = Session(@"C:\repos\Northwind.Orders") with { Process = new JobProcess.Running(101) };

        await Enricher.EnrichAsync([first, second], CancellationToken.None);

        registry.Snapshots.ShouldBe(1);
    }

    [Fact]
    public async Task SayWhetherASessionHasATranscriptToResumeFrom()
    {
        Session withMessages = Session(@"C:\repos\Northwind.Orders");
        Session untouched = Session(@"C:\repos\Northwind.Orders") with { SessionId = SessionId.From("never-sent-anything") };
        transcripts.WithMessages(withMessages.SessionId);

        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([withMessages, untouched], CancellationToken.None);

        rows[0].HasTranscript.ShouldBeTrue();
        rows[1].HasTranscript.ShouldBeFalse();
    }

    [Fact]
    public async Task NameTheRepositoryAndBranchOfASessionInAMainCheckout()
    {
        AnswerGit(@"C:\repos\Northwind.Orders", root: "C:/repos/Northwind.Orders", commonDir: "C:/repos/Northwind.Orders/.git", branch: "feature/x");
        Session session = Session(@"C:\repos\Northwind.Orders");

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Location.ShouldBe(new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders")));
        row.Repository.ShouldBe("Northwind.Orders");
        row.Head.ShouldBe(new Head.OnBranch(BranchName.From("feature/x")));
    }

    [Fact]
    public async Task NameTheParentRepositoryOfASessionInALinkedWorktree()
    {
        AnswerGit(@"C:\repos\Northwind.Orders-fix", root: "C:/repos/Northwind.Orders-fix", commonDir: "C:/repos/Northwind.Orders/.git", branch: "fix");
        Session session = Session(@"C:\repos\Northwind.Orders-fix");

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Location.ShouldBe(new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders")));
        row.Repository.ShouldBe("Northwind.Orders");
        row.Head.ShouldBe(new Head.OnBranch(BranchName.From("fix")));
    }

    [Fact]
    public async Task KnowNoBranchOfASessionWhoseRepositoryNamesNone()
    {
        AnswerGit(@"C:\repos\Northwind.Orders-spike", root: "C:/repos/Northwind.Orders-spike", commonDir: "C:/repos/Northwind.Orders/.git", branch: string.Empty);
        Session session = Session(@"C:\repos\Northwind.Orders-spike");

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Repository.ShouldBe("Northwind.Orders");
        row.Head.ShouldBe(new Head.Unknown());
        row.PullRequest.ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoBranch));
    }

    [Fact]
    public async Task FallBackToTheFolderNameOutsideAnyRepository()
    {
        Session session = Session(@"C:\Users\me\source\repos");

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Location.ShouldBe(new SessionLocation.Outside("repos"));
        row.Repository.ShouldBe("repos");
        row.Head.ShouldBe(new Head.Unknown());
        row.PullRequest.ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoBranch));
    }

    [Fact]
    public async Task KeepTheRootTextWhenGitNamesAnUnreadableRoot()
    {
        AnswerGit(@"C:\repos\Northwind.Orders", root: "repos/Northwind.Orders", commonDir: "Northwind.Orders/.git", branch: "main");
        Session session = Session(@"C:\repos\Northwind.Orders");

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Location.ShouldBe(new SessionLocation.Outside(@"repos\Northwind.Orders"));
        row.Repository.ShouldBe(@"repos\Northwind.Orders");
        row.Head.ShouldBe(new Head.OnBranch(BranchName.From("main")));
        row.PullRequest.ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoBranch));
    }

    [Fact]
    public async Task MarkASessionWhoseFolderHasGoneWithoutStartingGit()
    {
        Session session = Session(@"C:\repos\Northwind.Orders-fix-123");
        folders.DeleteTree(@"C:\repos\Northwind.Orders-fix-123");

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Location.ShouldBe(new SessionLocation.FolderGone("Northwind.Orders-fix-123"));
        row.Head.ShouldBe(new Head.Unknown());
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task MarkAFolderDeletedInsideTheCacheWindow()
    {
        AnswerGit(@"C:\repos\Northwind.Orders-fix-123", root: "C:/repos/Northwind.Orders-fix-123", commonDir: "C:/repos/Northwind.Orders/.git", branch: "fix-123");
        Session session = Session(@"C:\repos\Northwind.Orders-fix-123");
        SessionRowEnricher enricher = Enricher;

        SessionRow before = (await enricher.EnrichAsync([session], CancellationToken.None)).Single();
        folders.DeleteTree(@"C:\repos\Northwind.Orders-fix-123");
        clock.Advance(TimeSpan.FromSeconds(10));
        SessionRow after = (await enricher.EnrichAsync([session], CancellationToken.None)).Single();

        before.Location.ShouldBeOfType<SessionLocation.InRepository>();
        after.Location.ShouldBe(new SessionLocation.FolderGone("Northwind.Orders-fix-123"));
        after.Head.ShouldBe(new Head.Unknown());
    }

    [Fact]
    public async Task ReadAFolderThatComesBackWithGit()
    {
        AnswerGit(@"C:\repos\Northwind.Orders-fix-123", root: "C:/repos/Northwind.Orders-fix-123", commonDir: "C:/repos/Northwind.Orders/.git", branch: "fix-123");
        Session session = Session(@"C:\repos\Northwind.Orders-fix-123");
        folders.DeleteTree(@"C:\repos\Northwind.Orders-fix-123");
        SessionRowEnricher enricher = Enricher;

        SessionRow gone = (await enricher.EnrichAsync([session], CancellationToken.None)).Single();
        folders.WithDirectory(@"C:\repos\Northwind.Orders-fix-123");
        SessionRow back = (await enricher.EnrichAsync([session], CancellationToken.None)).Single();

        gone.Location.ShouldBe(new SessionLocation.FolderGone("Northwind.Orders-fix-123"));
        back.Location.ShouldBe(new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders")));
        processes.CapturedRequests.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task MarkASessionWithALiveTabOpenedHere()
    {
        Session session = Session(@"C:\repos\Northwind.Orders");
        TabRegistration live = TabRegistration.Pending(new TabOwner.ForSession(session.SessionId), TabPalette.Default[0], Fixtures.Noon.AddMinutes(-5)).ClaimedBy(7001, Fixtures.Noon.AddMinutes(-5));
        TabRegistration stale = TabRegistration.Pending(new TabOwner.ForSession(session.SessionId), TabPalette.Default[1], Fixtures.Noon.AddHours(-1));
        await store.WriteTabAsync(live);
        await store.WriteTabAsync(stale);
        registry.Running(7001, Fixtures.Noon.AddMinutes(-5));

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Tab.ShouldBe(new LiveTab.Open(TabPalette.Default[0]));
        (await store.ReadTabsAsync()).Count.ShouldBe(1, "the stale registration is removed on read");
    }

    [Fact]
    public async Task ShowAJobOwnedTabsColour()
    {
        Session.Background session = Session(@"C:\repos\Northwind.Orders");
        TabRegistration pending = TabRegistration.Pending(new TabOwner.ForJob(session.JobId), TabPalette.Default[2], Fixtures.Noon.AddSeconds(-3));
        await store.WriteTabAsync(pending);

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Tab.ShouldBe(new LiveTab.Open(TabPalette.Default[2]));
        (await store.ReadTabsAsync()).ShouldBe([pending], "a tab not yet claimed stays with its job");
    }

    [Fact]
    public async Task HandAJobOwnedTabToItsSessionOnceListed()
    {
        Session.Background session = Session(@"C:\repos\Northwind.Orders");
        TabRegistration claimed = TabRegistration.Pending(new TabOwner.ForJob(session.JobId), TabPalette.Default[2], Fixtures.Noon.AddSeconds(-3)).ClaimedBy(7001, Fixtures.Noon.AddSeconds(-2));
        await store.WriteTabAsync(claimed);
        registry.Running(7001, Fixtures.Noon.AddSeconds(-2));

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Tab.ShouldBe(new LiveTab.Open(TabPalette.Default[2]));
        (await store.ReadTabsAsync()).ShouldBe([claimed with { Owner = new TabOwner.ForSession(session.SessionId) }]);
    }

    [Fact]
    public async Task NotTakeTheConsolesOwnTabForASessionsTab()
    {
        Session session = Session(@"C:\repos\Northwind.Orders");
        await store.WriteTabAsync(TabRegistration.Pending(TabOwner.Console, TabPalette.Green, Fixtures.Noon.AddMinutes(-5)).ClaimedBy(7001, Fixtures.Noon.AddMinutes(-5)));
        registry.Running(7001, Fixtures.Noon.AddMinutes(-5));

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Tab.ShouldBe(new LiveTab.None());
        (await store.ReadTabsAsync()).ShouldHaveSingleItem("Cader's own live tab is kept");
    }

    [Fact]
    public async Task LocateAFolderWithTwoGitRuns()
    {
        AnswerGit(@"C:\repos\Northwind.Orders-fix", root: "C:/repos/Northwind.Orders-fix", commonDir: "C:/repos/Northwind.Orders/.git", branch: "fix");
        Session session = Session(@"C:\repos\Northwind.Orders-fix");

        SessionRow row = (await Enricher.EnrichAsync([session], CancellationToken.None)).Single();

        row.Location.ShouldBe(new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders")));
        row.Head.ShouldBe(new Head.OnBranch(BranchName.From("fix")));
        processes.CapturedRequests.Select(request => request.Arguments[0]).ShouldBe(["rev-parse", "branch"]);
    }

    [Fact]
    public async Task AskGitOnceForAWorkingDirectoryWithinTheCacheWindow()
    {
        AnswerGit(@"C:\repos\Northwind.Orders", root: "C:/repos/Northwind.Orders", commonDir: "C:/repos/Northwind.Orders/.git", branch: "main");
        Session first = Session(@"C:\repos\Northwind.Orders");
        Session second = Session(@"C:\repos\Northwind.Orders");
        SessionRowEnricher enricher = Enricher;

        await enricher.EnrichAsync([first, second], CancellationToken.None);
        int afterFirst = processes.CapturedRequests.Count;
        clock.Advance(TimeSpan.FromSeconds(10));
        await enricher.EnrichAsync([first], CancellationToken.None);
        int afterSecond = processes.CapturedRequests.Count;
        clock.Advance(TimeSpan.FromSeconds(31));
        await enricher.EnrichAsync([first], CancellationToken.None);

        afterSecond.ShouldBe(afterFirst);
        processes.CapturedRequests.Count.ShouldBeGreaterThan(afterSecond);
    }

    [Fact]
    public async Task AskGitAgainOnceTheCacheWindowHasPassedExactly()
    {
        AnswerGit(@"C:\repos\Northwind.Orders", root: "C:/repos/Northwind.Orders", commonDir: "C:/repos/Northwind.Orders/.git", branch: "main");
        Session session = Session(@"C:\repos\Northwind.Orders");
        SessionRowEnricher enricher = Enricher;

        await enricher.EnrichAsync([session], CancellationToken.None);
        int afterFirst = processes.CapturedRequests.Count;
        clock.Advance(TimeSpan.FromSeconds(30));
        await enricher.EnrichAsync([session], CancellationToken.None);

        processes.CapturedRequests.Count.ShouldBeGreaterThan(afterFirst);
    }

    [Fact]
    public async Task SurviveOverlappingRefreshes()
    {
        AnswerGit(@"C:\repos\Northwind.Orders", root: "C:/repos/Northwind.Orders", commonDir: "C:/repos/Northwind.Orders/.git", branch: "main");
        IReadOnlyList<Session> sessions = [.. Enumerable.Range(0, 20).Select(_ => Session(@"C:\repos\Northwind.Orders"))];
        SessionRowEnricher enricher = Enricher;

        IReadOnlyList<SessionRow>[] results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => enricher.EnrichAsync(sessions, CancellationToken.None)));

        results.ShouldAllBe(rows => rows.Count == 20 && rows.All(row => row.Repository == "Northwind.Orders" && row.Head == new Head.OnBranch(BranchName.From("main"))));
    }

    [Fact]
    public async Task CarryTheLocationAndTheTabColour()
    {
        AnswerGit(@"C:\repos\Northwind.Orders-fix", root: "C:/repos/Northwind.Orders-fix", commonDir: "C:/repos/Northwind.Orders/.git", branch: "fix");
        Session inWorktree = Session(@"C:\repos\Northwind.Orders-fix");
        await store.WriteTabAsync(TabRegistration.Pending(new TabOwner.ForSession(inWorktree.SessionId), TabPalette.Green, Fixtures.Noon.AddMinutes(-5)).ClaimedBy(7001, Fixtures.Noon.AddMinutes(-5)));
        registry.Running(7001, Fixtures.Noon.AddMinutes(-5));
        Session outside = Session(@"C:\Users\me\scratch\notes");

        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([inWorktree, outside], CancellationToken.None);

        rows[0].Location.ShouldBe(new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders")));
        rows[0].Tab.ShouldBe(new LiveTab.Open(TabPalette.Green));
        rows[1].Location.ShouldBe(new SessionLocation.Outside("notes"));
        rows[1].Tab.ShouldBe(new LiveTab.None());
    }

    [Fact]
    public async Task AskAgainAfterAFailedFolderRead()
    {
        const string Directory = @"C:\repos\Northwind.Orders-fix-123";
        AnswerRevParse(Directory, new ProcessResult(128, string.Empty, "fatal: detected dubious ownership in repository"), Located("C:/repos/Northwind.Orders-fix-123"));
        AnswerBranch(Directory, "fix-123");
        Session session = Session(Directory);
        SessionRowEnricher enricher = Enricher;

        SessionRow failed = (await enricher.EnrichAsync([session], CancellationToken.None)).Single();
        clock.Advance(TimeSpan.FromSeconds(5));
        SessionRow second = (await enricher.EnrichAsync([session], CancellationToken.None)).Single();

        failed.Location.ShouldBe(new SessionLocation.Outside("Northwind.Orders-fix-123"));
        second.Location.ShouldBe(new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders")));
        RevParseRuns.ShouldBe(2);
    }

    [Fact]
    public async Task KeepAFolderOutsideARepositoryForTheWindow()
    {
        Session session = Session(@"C:\Users\me\scratch\notes");
        SessionRowEnricher enricher = Enricher;

        await enricher.EnrichAsync([session], CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(5));
        await enricher.EnrichAsync([session], CancellationToken.None);
        int withinTheWindow = RevParseRuns;
        clock.Advance(TimeSpan.FromSeconds(30));
        await enricher.EnrichAsync([session], CancellationToken.None);

        withinTheWindow.ShouldBe(1);
        RevParseRuns.ShouldBe(2);
    }

    [Fact]
    public async Task ShowTheLastGoodAnswerWhenAReadFails()
    {
        const string Directory = @"C:\repos\Northwind.Orders-fix-123";
        AnswerRevParse(Directory, Located("C:/repos/Northwind.Orders-fix-123"), new ProcessResult(128, string.Empty, "fatal: detected dubious ownership in repository"), Located("C:/repos/Northwind.Orders-fix-123"));
        AnswerBranch(Directory, "fix-123");
        Session session = Session(Directory);
        SessionRowEnricher enricher = Enricher;

        await enricher.EnrichAsync([session], CancellationToken.None);
        clock.Advance(TimeSpan.FromMinutes(1));
        SessionRow failed = (await enricher.EnrichAsync([session], CancellationToken.None)).Single();
        clock.Advance(TimeSpan.FromSeconds(5));
        SessionRow recovered = (await enricher.EnrichAsync([session], CancellationToken.None)).Single();

        failed.Location.ShouldBe(new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders")));
        failed.Head.ShouldBe(new Head.OnBranch(BranchName.From("fix-123")));
        recovered.Location.ShouldBe(failed.Location);
        RevParseRuns.ShouldBe(3);
    }

    [Fact]
    public async Task LocateUpToEightFoldersAtOnce()
    {
        Session[] sessions = [.. Enumerable.Range(1, 10).Select(number => InWorktree($"fix-{number:00}"))];
        HeldRuns runs = new(IsRevParse);
        runs.Attach(processes);

        Task<IReadOnlyList<SessionRow>> enriching = Enricher.EnrichAsync(sessions, CancellationToken.None);
        try
        {
            await runs.WhenStarted(IsRevParse, 8).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            runs.CountStarted(IsRevParse).ShouldBe(8, "the other two wait for a free slot");
        }
        finally
        {
            runs.OpenAll();
        }

        (await enriching).Count.ShouldBe(10);
        runs.MostAtOnce.ShouldBe(8);
    }

    [Fact]
    public async Task LocateAFolderSharedByTwoSessionsOnce()
    {
        Session first = InWorktree("fix-shared");
        Session second = Session(@"C:\repos\Northwind.Orders-fix-shared");

        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([first, second], CancellationToken.None);

        rows.Select(row => row.Location).Distinct().ShouldHaveSingleItem().ShouldBe(new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders")));
        RevParseRuns.ShouldBe(1);
    }

    [Fact]
    public async Task KeepTheListingsOrder()
    {
        string[] branches = ["fix-a", "fix-b", "fix-c", "fix-d"];
        Session[] sessions = [.. branches.Select(InWorktree)];
        HeldRuns runs = new(IsRevParse);
        runs.Attach(processes);

        Task<IReadOnlyList<SessionRow>> enriching = Enricher.EnrichAsync(sessions, CancellationToken.None);
        try
        {
            await runs.WhenStarted(IsRevParse, branches.Length).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            await runs.OpenInTurn(IsRevParse, [.. branches.Reverse().Select(branch => $@"C:\repos\Northwind.Orders-{branch}")]);
        }
        finally
        {
            runs.OpenAll();
        }

        (await enriching).Select(row => (row.Session.SessionId, row.Head)).ShouldBe(
            [.. sessions.Zip(branches, (session, branch) => (session.SessionId, (Head)new Head.OnBranch(BranchName.From(branch))))],
            "the last folder answered first, yet each row keeps its own branch in the listing's order");
    }

    private static bool IsRevParse(ProcessRequest request) => request.Arguments.Contains("--show-toplevel");

    /// <summary>A session in a worktree of Northwind.Orders on the branch of that name, git answering for its folder.</summary>
    private Session.Background InWorktree(string branch)
    {
        string folder = $@"C:\repos\Northwind.Orders-{branch}";
        AnswerGit(folder, root: folder.Replace('\\', '/'), commonDir: "C:/repos/Northwind.Orders/.git", branch: branch);

        return Session(folder);
    }

    private int RevParseRuns => processes.CapturedRequests.Count(request => request.Arguments.Contains("--show-toplevel"));

    private static ProcessResult Located(string root) => new(0, root + "\nC:/repos/Northwind.Orders/.git\n", string.Empty);

    private void AnswerRevParse(string directory, params ProcessResult[] results)
    {
        processes.AnswerInTurn(request => request.WorkingDirectory == new WorkingFolder.At(directory) && request.Arguments.Contains("--show-toplevel"), results);
    }

    private void AnswerBranch(string directory, string branch)
    {
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(directory) && request.Arguments.Contains("--show-current"), new ProcessResult(0, branch + "\n", string.Empty));
    }
    private void AnswerGit(string directory, string root, string commonDir, string branch)
    {
        folders.WithDirectory(directory);
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(directory) && request.Arguments.Contains("--show-toplevel"), new ProcessResult(0, root + "\n" + commonDir + "\n", string.Empty));
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(directory) && request.Arguments.Contains("--show-current"), new ProcessResult(0, branch + "\n", string.Empty));
    }

    /// <summary>A job without a process in <paramref name="workingDirectory"/>, which exists until a fact removes it.</summary>
    private Session.Background Session(string workingDirectory)
    {
        folders.WithDirectory(workingDirectory);

        return new Session.Background(SessionId.From(Guid.NewGuid().ToString()), JobId.From("81cdb0f9"), Listed.As("name"), FolderPath.From(workingDirectory), Fixtures.Noon, DisplayState.Working, new JobProcess.None());
    }

    private static AutomatedRun Run(int processId)
    {
        return new AutomatedRun(SessionId.From(Guid.NewGuid().ToString()), FolderPath.From(@"C:\repos\Northwind.Orders-fix"), processId);
    }

    [Fact]
    public async Task CarryEachRowsDescription()
    {
        Session.Background described = Session(@"C:\repos\Northwind.Orders") with { SessionId = SessionId.From("81cdb0f9-1111-2222-3333-444455556666") };
        Session.Background plain = Session(@"C:\repos\Northwind.Billing") with { SessionId = SessionId.From("0a1b2c3d-1111-2222-3333-444455556666") };
        SessionDescription description = SessionDescription.From("Chase the stock import");
        await store.WriteDescriptionAsync(new DescribedSession(JobId.From("81cdb0f9"), description, Fixtures.Noon));

        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([described, plain], CancellationToken.None);

        rows.Select(row => row.Description).ShouldBe([new OptionalDescription.Given(description), new OptionalDescription.None()]);
    }

    [Fact]
    public async Task CarryNoDescriptionForASessionIdWithNoJobId()
    {
        await store.WriteDescriptionAsync(new DescribedSession(JobId.From("81cdb0f9"), SessionDescription.From("Chase the stock import"), Fixtures.Noon));

        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([Session(@"C:\repos\Northwind.Orders") with { SessionId = SessionId.From("sess-1") }], CancellationToken.None);

        rows.ShouldHaveSingleItem().Description.ShouldBe(new OptionalDescription.None());
    }

    [Fact]
    public async Task CarryEachRowsAccount()
    {
        OrganisationId northwind = OrganisationId.From("6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91");
        KnownAccount work = new(northwind, "me@northwind.example", "Northwind Traders", AccountLabel.From("work"), Renamed: true);
        await store.WriteAccountsAsync([work]);
        await accounts.LoadAsync();
        Session.Background owned = Session(@"C:\repos\Northwind.Orders");
        Session.Background older = Session(@"C:\repos\Northwind.Billing");
        transcripts.WithOwner(owned.SessionId, northwind);

        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([owned, older], CancellationToken.None);

        rows.Select(row => row.Account).ShouldBe([new RowAccount.Known(work, LoggedInNow: false), new RowAccount.Unrecorded()]);
    }

    [Fact]
    public async Task AskForAFreshLoginWhenARowsOrganisationIsUnseen()
    {
        OrganisationId northwind = OrganisationId.From("6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91");
        OrganisationId contoso = OrganisationId.From("0b9d4e2f-7a6c-4f3e-8d1b-5c2a9e7f4b60");
        logins.AnswerAll(new ProcessResult(0, $$"""{"loggedIn":true,"email":"me@northwind.example","orgId":"{{northwind.Value}}","orgName":"Northwind Traders"}""", string.Empty));
        Session.Background session = Session(@"C:\repos\Northwind.Orders");
        transcripts.WithOwner(session.SessionId, contoso);

        await Enricher.EnrichAsync([session], CancellationToken.None);
        await accounts.RefreshStaleAsync(anyUnseen: false);
        clock.Advance(TimeSpan.FromMinutes(1));
        await Enricher.EnrichAsync([session], CancellationToken.None);
        await accounts.RefreshStaleAsync(anyUnseen: false);

        logins.CapturedRequests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task AskForAFreshLoginWhenOneOfSeveralRowsOrganisationsIsUnseen()
    {
        OrganisationId northwind = OrganisationId.From("6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91");
        OrganisationId contoso = OrganisationId.From("0b9d4e2f-7a6c-4f3e-8d1b-5c2a9e7f4b60");
        logins.AnswerAll(new ProcessResult(0, $$"""{"loggedIn":true,"email":"me@northwind.example","orgId":"{{northwind.Value}}","orgName":"Northwind Traders"}""", string.Empty));
        Session.Background remembered = Session(@"C:\repos\Northwind.Orders");
        Session.Background unseen = Session(@"C:\repos\Northwind.Billing");
        transcripts.WithOwner(remembered.SessionId, northwind);
        transcripts.WithOwner(unseen.SessionId, contoso);

        await Enricher.EnrichAsync([remembered, unseen], CancellationToken.None);
        await accounts.RefreshStaleAsync(anyUnseen: false);
        clock.Advance(TimeSpan.FromMinutes(1));
        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([remembered, unseen], CancellationToken.None);
        await accounts.RefreshStaleAsync(anyUnseen: false);

        rows[0].Account.ShouldBeOfType<RowAccount.Known>();
        logins.CapturedRequests.Count.ShouldBe(2, "contoso is still unseen though northwind is remembered");
    }

    [Fact]
    public async Task LeaveTheLoginForFifteenMinutesWhenEveryOrganisationIsRemembered()
    {
        OrganisationId northwind = OrganisationId.From("6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91");
        logins.AnswerAll(new ProcessResult(0, $$"""{"loggedIn":true,"email":"me@northwind.example","orgId":"{{northwind.Value}}","orgName":"Northwind Traders"}""", string.Empty));
        Session.Background session = Session(@"C:\repos\Northwind.Orders");
        transcripts.WithOwner(session.SessionId, northwind);

        await Enricher.EnrichAsync([session], CancellationToken.None);
        await accounts.RefreshStaleAsync(anyUnseen: false);
        clock.Advance(TimeSpan.FromMinutes(1));
        await Enricher.EnrichAsync([session], CancellationToken.None);
        await accounts.RefreshStaleAsync(anyUnseen: false);

        logins.CapturedRequests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task NotWaitForTheLogin()
    {
        TaskCompletionSource release = new();
        List<IReadOnlyList<string>> started = [];
        logins.WhileRunning = request =>
        {
            started.Add(request.Arguments);
            return release.Task;
        };

        IReadOnlyList<SessionRow> rows = await Enricher.EnrichAsync([Session(@"C:\repos\Northwind.Orders")], CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        rows.Single().Account.ShouldBe(new RowAccount.Unrecorded());
        started.ShouldBe([["auth", "status", "--json"]]);
        release.SetResult();
    }

    public void Dispose()
    {
        catalogue.Dispose();
        accounts.Dispose();
    }
}