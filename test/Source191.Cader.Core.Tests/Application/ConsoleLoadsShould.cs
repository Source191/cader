using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class ConsoleLoadsShould : IDisposable
{
    private const string Claude = @"C:\Users\me\.local\bin\claude.exe";
    private const string Root = @"C:\Users\me\source\repos";
    private const string Repository = @"C:\Users\me\source\repos\Northwind.Orders";
    private const string Worktree = @"C:\Users\me\source\repos\Northwind.Orders-fix-orders";
    private const string SettingsFile = @"C:\Users\me\AppData\Local\Cader\config.json";

    // A running background session in a worktree, and an automated run (interactive, a process, no status).
    private const string Listing = """
        [{"pid":7001,"id":"81cdb0f9","cwd":"C:\\Users\\me\\source\\repos\\Northwind.Orders-fix-orders","kind":"background","startedAt":1,"sessionId":"81cdb0f9-1111","name":"fix-orders","status":"idle","state":"blocked"},
         {"pid":300,"cwd":"C:\\Users\\me\\source\\repos\\Northwind.Orders","kind":"interactive","startedAt":2,"sessionId":"0fe9bf3e-2222","name":"tmp-9d"}]
        """;

    private readonly FakeProcessRunner claudeRuns = new FakeProcessRunner()
        .Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, Listing, string.Empty));

    private readonly FakeProcessRunner gitRuns = new FakeProcessRunner()
        .AnswerAll(new ProcessResult(0, string.Empty, string.Empty))
        .Answer(request => request.Arguments.Contains("--porcelain"), new ProcessResult(0, "worktree C:/Users/me/source/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n\nworktree C:/Users/me/source/repos/Northwind.Orders-fix-orders\nHEAD b\nbranch refs/heads/fix-orders\n", string.Empty))
        .Answer(request => request.Arguments.Contains("rev-list"), new ProcessResult(0, "0\n", string.Empty));

    private readonly FakeFolders folders = new FakeFolders().WithDirectory(Path.Combine(Repository, ".git", "objects")).WithDirectory(Worktree);
    private readonly FakeProcessRegistry registry = new();
    private readonly InMemoryState store = new();
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly CurrentSettings settings = TestSettings.Current(Root);
    private readonly PullRequestCatalogue catalogue;
    private readonly AccountCatalogue accounts;
    private readonly RecordingSink sink = new();
    private readonly DiagnosticLog log;
    private readonly RefreshCounts refreshes;
    private readonly FakeFolderChanges changes = new();
    private readonly StaleRepositories stale = new();
    private readonly ChangeWatches watches;
    private readonly RecordedProgress<ViewInput> inputs = new();
    private readonly LatestWorktrees latestWorktrees = new();

    public ConsoleLoadsShould()
    {
        log = new DiagnosticLog(clock, [sink]);
        refreshes = new RefreshCounts(clock, log);
        RefreshSchedule schedule = new(() => RefreshInterval.Off, clock, new LaunchHold());
        watches = new ChangeWatches(changes, schedule, schedule, stale, log);
        accounts = new AccountCatalogue(new ClaudeCli(new FakeProcessRunner(), Claude), store, clock);
        catalogue = new PullRequestCatalogue(new GitCli(new FakeProcessRunner().AnswerAll(new ProcessResult(2, string.Empty, string.Empty)), "git", new FakeTimeProvider(Fixtures.Noon)), new FakePullRequests(), clock, new RefreshCounts(clock, new DiagnosticLog(clock, [])));
    }

    [Fact]
    public async Task RefreshTheSessionsWithTheirAutomatedRuns()
    {
        registry.InTree(300, "claude", 1).Using(300, Fixtures.Noon.AddSeconds(-20), MemorySize.FromMegabytes(216));

        ViewInput loaded = await Loads().LoadSessionsAsync(TestContext.Current.CancellationToken);

        RowsLoaded rows = loaded.ShouldBeOfType<RowsLoaded>();
        rows.Rows.Select(row => row.Session.Name).ShouldBe([Listed.As("fix-orders")]);
        rows.AutomatedRuns.ShouldBe(new AutomatedRuns(1, MemorySize.FromMegabytes(216)));
    }

    [Fact]
    public async Task ScanWithTheLatestListingsSessions()
    {
        ConsoleLoads loads = Loads();

        await loads.LoadSessionsAsync(TestContext.Current.CancellationToken);
        ViewInput scanned = await loads.ScanWorktreesAsync(LoadScope.WhatChanged, inputs, TestContext.Current.CancellationToken);

        WorktreeRow row = scanned.ShouldBeOfType<WorktreeRowsLoaded>().Rows.ShouldHaveSingleItem();
        row.Path.ShouldBe(FolderPath.From(Worktree));
        row.Session.ShouldBe(new WorktreeSession.Running(SessionId.From("81cdb0f9-1111"), Listed.As("fix-orders")));
        claudeRuns.CapturedRequests.Count(request => request.Arguments.Contains("agents")).ShouldBe(1, "the scan runs no listing of its own");
    }

    [Fact]
    public async Task ReadTheConfigRowsWithTheSetupFacts()
    {
        SetupFacts nothingSetUp = new(TestSettings.ThisCopy, new SetupState.At(SettingsFile), new SetupState.Folder(TestSettings.DefaultClaudeFolder), new SetupState.LogFile(new FakeDiagnosticLogFiles().Read()), new SetupState.NotSetUp(), new SetupState.NotSetUp(), TestSettings.GitHubCli, TestSettings.AzureCli, new SetupState.Never());

        ViewInput read = await Loads().ReadConfigAsync(TestContext.Current.CancellationToken);

        read.ShouldBeOfType<ConfigRowsLoaded>().Rows.ShouldBe(ConfigRows.For(settings.Value, nothingSetUp, []));
    }

    [Fact]
    public async Task MarkARepositoryRootThatIsNotFound()
    {
        const string Missing = @"C:\temp\source\repos";
        folders.WithDirectory(Root);
        await settings.UpdateAsync(_ => TestSettings.For(Root, Missing));
        ConsoleLoads loads = Loads();

        IReadOnlyList<ConfigRow> read = (await loads.ReadConfigAsync(TestContext.Current.CancellationToken)).ShouldBeOfType<ConfigRowsLoaded>().Rows;

        read.OfType<ConfigRow.RepositoryRoot>().Select(root => (root.Path.Value, root.Found)).ShouldBe([(Root, true), (Missing, false)]);
        loads.ConfigRowsWhileReading().OfType<ConfigRow.RepositoryRoot>().ShouldAllBe(root => root.Found, "nothing is known to be missing before the read");
    }

    [Fact]
    public async Task ShowTheConfigRowsAsReadingFirst()
    {
        ConsoleLoads loads = Loads();

        IReadOnlyList<ConfigRow> before = loads.ConfigRowsWhileReading();
        await settings.UpdateAsync(_ => settings.Value.WithUpdateCheckToggled());
        IReadOnlyList<ConfigRow> after = loads.ConfigRowsWhileReading();

        before.ShouldBe(ConfigRows.For(TestSettings.For(Root), SetupFacts.Reading, []));
        after.ShouldBe(ConfigRows.For(TestSettings.For(Root).WithUpdateCheckToggled(), SetupFacts.Reading, []));
        after.ShouldNotBe(before);
    }

    [Fact]
    public async Task TimeTheListingAndTheEnrichmentApart()
    {
        claudeRuns.OnRun = _ => clock.Advance(TimeSpan.FromMilliseconds(1700));
        gitRuns.OnRun = _ => clock.Advance(TimeSpan.FromMilliseconds(30));

        await Loads().LoadSessionsAsync(TestContext.Current.CancellationToken);

        TimeSpan listing = TimeSpan.FromMilliseconds(1700);
        TimeSpan enrichment = TimeSpan.FromMilliseconds(30 * gitRuns.CapturedRequests.Count);
        enrichment.ShouldBeGreaterThan(TimeSpan.Zero, "the enrichment ran git");
        refreshes.Snapshot().ShouldBe([
            new RefreshCount(RefreshPart.SessionsListing, new DurationFigures(1, listing, listing, listing)),
            new RefreshCount(RefreshPart.SessionsEnrichment, new DurationFigures(1, enrichment, enrichment, enrichment)),
        ]);
        log.Snapshot().ShouldBeEmpty();
    }

    [Fact]
    public async Task StartTheFirstScanBeforeTheFirstListingReturns()
    {
        TaskCompletionSource listingHeld = new(TaskCreationOptions.RunContinuationsAsynchronously);
        claudeRuns.WhileRunning = _ => listingHeld.Task;
        HeldRuns git = new(_ => false);
        git.Attach(gitRuns);
        ConsoleLoads loads = Loads();

        Task<ViewInput> listing = loads.LoadSessionsAsync(TestContext.Current.CancellationToken);
        Task<ViewInput> scan = loads.ScanWorktreesAsync(LoadScope.WhatChanged, inputs, TestContext.Current.CancellationToken);
        try
        {
            await git.WhenStarted(request => request.Arguments[0] == "worktree", 1).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            scan.IsCompleted.ShouldBeFalse("its rows wait for the listing");
        }
        finally
        {
            listingHeld.TrySetResult();
        }

        await listing;
        WorktreeRow row = (await scan).ShouldBeOfType<WorktreeRowsLoaded>().Rows.ShouldHaveSingleItem();
        row.Session.ShouldBe(new WorktreeSession.Running(SessionId.From("81cdb0f9-1111"), Listed.As("fix-orders")), "the rows shown after the listing mark its sessions");
    }

    [Fact]
    public async Task ReportNoRowsBeforeTheSessionsArrive()
    {
        const string Billing = @"C:\Users\me\source\repos\Northwind.Billing";
        const string Shipping = @"C:\Users\me\source\repos\Northwind.Shipping";
        foreach (string repository in new[] { Billing, Shipping })
        {
            folders.WithDirectory(Path.Combine(repository, ".git", "objects"));
            gitRuns.Answer(request => request.WorkingDirectory == new WorkingFolder.At(repository) && request.Arguments.Contains("--porcelain"), new ProcessResult(0, $"worktree {repository.Replace('\\', '/')}\nHEAD c\nbranch refs/heads/main\n", string.Empty));
        }

        TaskCompletionSource listingHeld = new(TaskCreationOptions.RunContinuationsAsynchronously);
        claudeRuns.WhileRunning = _ => listingHeld.Task;
        HeldRuns git = new(request => request.WorkingDirectory == new WorkingFolder.At(Shipping));
        git.Attach(gitRuns);
        ConsoleLoads loads = Loads();

        Task<ViewInput> listing = loads.LoadSessionsAsync(TestContext.Current.CancellationToken);
        Task<ViewInput> scan = loads.ScanWorktreesAsync(LoadScope.WhatChanged, inputs, TestContext.Current.CancellationToken);
        IReadOnlyList<WorktreeRowsPartial> beforeTheListing;
        WorktreeRowsPartial onceListed;
        try
        {
            await inputs.WhenReported(input => input is WorktreeRowsPartial { Count.Read: 2 }).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            beforeTheListing = [.. inputs.Reports.OfType<WorktreeRowsPartial>()];
            listingHeld.TrySetResult();
            await inputs.WhenReported(input => input is WorktreeRowsPartial { Rows.Count: > 0 }).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            onceListed = inputs.Reports.OfType<WorktreeRowsPartial>().First(input => input.Rows.Count > 0);
        }
        finally
        {
            listingHeld.TrySetResult();
            git.OpenAll();
        }

        await listing;
        await scan;
        beforeTheListing.ShouldAllBe(input => input.Rows.Count == 0, "no row shows sessions from before the first listing");
        beforeTheListing[^1].Count.ShouldBe(new ScanCount(2, 3), "the count needs no sessions");
        onceListed.Count.ShouldBe(new ScanCount(2, 3), "Northwind.Billing's and Northwind.Orders' rows, held for the listing, come at once");
        WorktreeRow row = onceListed.Rows.ShouldHaveSingleItem();
        row.Path.ShouldBe(FolderPath.From(Worktree));
        row.Session.ShouldBe(new WorktreeSession.Running(SessionId.From("81cdb0f9-1111"), Listed.As("fix-orders")));
    }

    [Fact]
    public async Task TimeTheScanWithoutTheWaitForTheListing()
    {
        TaskCompletionSource listingHeld = new(TaskCreationOptions.RunContinuationsAsynchronously);
        claudeRuns.WhileRunning = _ => listingHeld.Task;
        claudeRuns.OnRun = _ => clock.Advance(TimeSpan.FromSeconds(9));
        gitRuns.OnRun = _ => clock.Advance(TimeSpan.FromSeconds(1));
        ConsoleLoads loads = Loads();

        Task<ViewInput> listing = loads.LoadSessionsAsync(TestContext.Current.CancellationToken);
        Task<ViewInput> scan = loads.ScanWorktreesAsync(LoadScope.WhatChanged, inputs, TestContext.Current.CancellationToken);
        int scanRuns;
        try
        {
            // The scan's git runs take a second each, so its count is written as a slow line before the listing returns.
            await sink.WhenWritten(line => line.Contains("slow refresh worktrees scan", StringComparison.Ordinal)).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            scanRuns = gitRuns.CapturedRequests.Count;
        }
        finally
        {
            listingHeld.TrySetResult();
        }

        await listing;
        await scan;

        refreshes.Snapshot().Single(count => count.Part == RefreshPart.WorktreesScan).Durations.Longest.ShouldBe(TimeSpan.FromSeconds(scanRuns), "git's runs alone; the listing's 9 s came after them");
    }

    [Fact]
    public async Task NotTimeAFailedListing()
    {
        claudeRuns.Fail(new System.ComponentModel.Win32Exception(2, "The system cannot find the file specified."));

        await Should.ThrowAsync<System.ComponentModel.Win32Exception>(() => Loads().LoadSessionsAsync(TestContext.Current.CancellationToken));

        refreshes.Snapshot().ShouldBeEmpty();
    }

    [Fact]
    public async Task ReadTheLogRowsAgainAfterAClear()
    {
        FakeDiagnosticLogFiles files = new FakeDiagnosticLogFiles().WithCurrent(2_516_582).WithOlder(10_485_700);
        ConsoleLoads loads = Loads(files);

        IReadOnlyList<ConfigRow> before = (await loads.ReadConfigAsync(TestContext.Current.CancellationToken)).ShouldBeOfType<ConfigRowsLoaded>().Rows;
        await new ClearDiagnosticLogHandler(files, log).HandleAsync(new ClearDiagnosticLog(files.Read()), TestContext.Current.CancellationToken);
        IReadOnlyList<ConfigRow> after = (await loads.ReadConfigAsync(TestContext.Current.CancellationToken)).ShouldBeOfType<ConfigRowsLoaded>().Rows;

        before.OfType<ConfigRow.Setup>().ShouldContain(row => row.Item == SetupItem.OlderDiagnosticLogFile);
        after.OfType<ConfigRow.Setup>().ShouldNotContain(row => row.Item == SetupItem.OlderDiagnosticLogFile);
        after.OfType<ConfigRow.Setup>().Single(row => row.Item == SetupItem.DiagnosticLogFile).State.ShouldBe(new SetupState.LogOff(new FakeDiagnosticLogFiles().Read()));
    }

    [Fact]
    public void WatchTheClaudeFoldersAndTheRootsAsTheConsoleOpens()
    {
        Loads().FollowChanges();

        changes.Live.Select(watch => watch.Folder.Value).ShouldBe([@"C:\Users\me\.claude\sessions", @"C:\Users\me\.claude\jobs", Root]);
    }

    [Fact]
    public async Task WatchEachRepositoryTheScanFoundOnceItReturns()
    {
        ConsoleLoads loads = Loads();
        loads.FollowChanges();
        await loads.LoadSessionsAsync(TestContext.Current.CancellationToken);

        await loads.ScanWorktreesAsync(LoadScope.WhatChanged, inputs, TestContext.Current.CancellationToken);

        changes.Live.Select(watch => watch.Folder.Value).ShouldContain(Path.Combine(Repository, ".git"));
        changes.Live.Count.ShouldBe(4);
    }

    [Fact]
    public async Task PublishTheScannedRowsForTheTidyUp()
    {
        ConsoleLoads loads = Loads();
        WorktreeScan before = latestWorktrees.Value;
        await loads.LoadSessionsAsync(TestContext.Current.CancellationToken);

        ViewInput scanned = await loads.ScanWorktreesAsync(LoadScope.WhatChanged, inputs, TestContext.Current.CancellationToken);

        before.ShouldBe(new WorktreeScan.NotScannedYet());
        latestWorktrees.Value.ShouldBeOfType<WorktreeScan.Scanned>().Rows.ShouldBe(scanned.ShouldBeOfType<WorktreeRowsLoaded>().Rows);
    }

    [Fact]
    public async Task MarkEveryRepositoryForF5AndAnActionsReload()
    {
        ConsoleLoads loads = Loads();
        await loads.LoadSessionsAsync(TestContext.Current.CancellationToken);
        await loads.ScanWorktreesAsync(LoadScope.WhatChanged, inputs, TestContext.Current.CancellationToken);
        int afterFirst = ListingRuns;

        await loads.ScanWorktreesAsync(LoadScope.WhatChanged, inputs, TestContext.Current.CancellationToken);
        int afterTimed = ListingRuns;
        await loads.ScanWorktreesAsync(LoadScope.Everything, inputs, TestContext.Current.CancellationToken);

        (afterTimed - afterFirst).ShouldBe(0, "a timed rescan or a show reuses what the last scan read");
        (ListingRuns - afterTimed).ShouldBe(1, "F5 and the reload after an action read every repository again");
    }

    private int ListingRuns => gitRuns.CapturedRequests.Count(request => request.Arguments[0] == "worktree");

    private ConsoleLoads Loads()
    {
        return Loads(new FakeDiagnosticLogFiles());
    }

    private ConsoleLoads Loads(FakeDiagnosticLogFiles logFiles)
    {
        GitCli git = new(gitRuns, "git", new FakeTimeProvider(Fixtures.Noon));
        SessionRowEnricher enricher = new(git, folders, store, store, registry, clock, new FakeTranscripts(), catalogue, accounts);
        WorktreeInventory inventory = new(git, folders, settings, catalogue, new OriginPruner(git, clock, log), stale, clock, log);
        SetupFactsReader setup = new(new FakeTerminalFragment(), new FakeTerminalSettings(), new FakeClaudeSettings(new NotificationChannelState.Unset()), store, logFiles, TestSettings.DefaultClaudeFolder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        return new ConsoleLoads(new LatestSessions(new ClaudeCli(claudeRuns, Claude)), enricher, inventory, setup, settings, folders, accounts, refreshes, watches, TestSettings.DefaultClaudeFolder, latestWorktrees);
    }

    public void Dispose()
    {
        catalogue.Dispose();
        accounts.Dispose();
        watches.Dispose();
    }
}