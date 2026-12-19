using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Reporting;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using System.ComponentModel;
using System.Web;

namespace Source191.Cader.Core.Tests.Application.Diagnostics;

/// <summary>
/// The promise the diagnostic log makes: the console's real collaborators, run through the flows a user does every day over
/// fixtures full of names, folders, ids, a prompt and program output that names them, record none of those values in
/// any line, in the counts or in the crash file.
/// </summary>
public sealed class DiagnosticsPrivacyShould : IDisposable
{
    private const string Claude = @"C:\Users\me\.local\bin\claude.exe";
    private const string OwnExecutable = @"C:\Users\me\.dotnet\tools\cader.exe";
    private const string DiagnosticLogFile = @"C:\Users\me\AppData\Local\Cader\cader.log";
    private const string RepositoryRoot = @"C:\Users\me\source\repos";
    private const string Repository = @"C:\Users\me\source\repos\Northwind.Orders";
    private const string WorktreeRoot = @"C:\Users\me\source\worktrees";
    private const string Worktree = @"C:\Users\me\source\worktrees\Northwind.Orders-fix-flaky-tests";
    private const string Branch = "fix-flaky-tests";
    private const string Name = "Fix flaky tests";
    private const string Job = "81cdb0f9";
    private const string SessionIdentity = "1a4d2d86-8e87-44fe-a9f7-61d47d481ae3";
    private const string Prompt = "Refactor the PaymentGateway retry loop";
    private const string Description = "Audit the refund queue";
    private const string Email = "ledger@northwind.example";
    private const string OrganisationName = "Northwind Traders";
    private const string Organisation = "6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91";
    private const string Label = "ledger";
    private const string GitRefusal = @"fatal: 'C:/Users/me/source/worktrees/Northwind.Orders-fix-flaky-tests' contains modified or untracked files, use --force to delete it";

    private static readonly string Listing = $$"""[{"pid":4242,"id":"{{Job}}","cwd":"C:\\Users\\me\\source\\repos\\Northwind.Orders","kind":"background","startedAt":1,"sessionId":"{{SessionIdentity}}","name":"{{Name}}","status":"idle","state":"blocked"}]""";
    private static readonly string Started = $"Starting background service…\nbackgrounded · {Job} · {Name} (idle — send a prompt to start)\n";

    /// <summary>Every value the fixtures above seed, in each spelling a program might print it.</summary>
    private static readonly string[] Seeded =
    [
        @"C:\Users\me", "C:/Users/me", @"C:\\Users\\me", "Northwind", Branch, Name, Job, SessionIdentity, Prompt, "PaymentGateway", Description, "refund queue", "fatal", "modified or untracked", Email, "northwind", OrganisationName, Organisation, Label,
    ];

    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly RecordingSink sink = new();
    private readonly ProcessCounts counts = new();
    private readonly FakeCrashFile crashFile = new();
    private readonly DiagnosticLog log;
    private readonly RefreshCounts refreshes;
    private readonly FakeProcessRunner children;
    private readonly RecordedProcessRunner processes;
    private readonly AccountCatalogue accounts;

    public DiagnosticsPrivacyShould()
    {
        log = new DiagnosticLog(clock, [sink]);
        refreshes = new RefreshCounts(clock, log);
        children = new FakeProcessRunner()
            .AnswerAll(new ProcessResult(0, $"worktree {Repository}\nbranch refs/heads/{Branch}\n", string.Empty))
            .Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(0, Started, string.Empty))
            .Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, Listing, string.Empty))
            .Answer(request => request.Arguments.Contains("remove"), new ProcessResult(128, string.Empty, GitRefusal))
            .Answer(request => request.Arguments.Contains("auth"), new ProcessResult(0, $$"""{"loggedIn":true,"email":"{{Email}}","orgId":"{{Organisation}}","orgName":"{{OrganisationName}}"}""", string.Empty));
        processes = new RecordedProcessRunner(children, log, counts, clock);
        accounts = new AccountCatalogue(new ClaudeCli(processes, Claude), new InMemoryState(), clock);
    }

    [Fact]
    public async Task RecordNothingFromTheFixtures()
    {
        await RunTheDailyFlowsAsync();

        IReadOnlyList<string> lines = sink.Lines;
        lines.ShouldContain(line => line.Contains("effect OpenTabForSession -> OpenTabOutcome.Opened", StringComparison.Ordinal));
        lines.ShouldContain(line => line.Contains("effect StartSession -> StartSessionOutcome.StartedAndOpened", StringComparison.Ordinal));
        lines.ShouldContain(line => line.Contains("failed Effect RemoveWorktree: GitException", StringComparison.Ordinal));
        lines.ShouldContain(line => line.Contains("failed Load SessionsViewState: InvalidOperationException", StringComparison.Ordinal));
        lines.Any(DiagnosticLine.IsCrashLine).ShouldBeTrue();
        lines.ShouldContain(line => line.Contains("slow refresh worktrees scan in ", StringComparison.Ordinal));
        DiagnosticLine.Render(counts, Fixtures.Noon).ShouldContain($"2026-10-23T12:00:00.000Z [{Environment.ProcessId}] counts since start git worktree remove exit 128: 1 run, median 0 ms, p95 0 ms, longest 0 ms");
        string everything = string.Join('\n', [.. lines, crashFile.Written ?? string.Empty, .. DiagnosticLine.Render(new PerformanceCounts(counts, refreshes, new StallCounts(), new DurationSample(), new OwnProcessMeter(new FakeProcessRegistry(), Environment.ProcessId)), Fixtures.Noon)]);
        Seeded.Where(value => everything.Contains(value, StringComparison.OrdinalIgnoreCase)).ShouldBeEmpty();
    }

    [Fact]
    public async Task ReportNothingFromTheFixturesButTheTitleTyped()
    {
        await RunTheDailyFlowsAsync();
        ReportTitle title = ReportTitle.From("Northwind.Orders secret title");
        Started start = new(new ToolVersion("0.17.0-preview.6"), new Version(2, 1, 312), new Version(10, 0, 26100), new Version(10, 0, 14), 120, 36);
        ProblemReport report = await new ProblemReports(log, counts, crashFile, () => start, TestSettings.Current(Repository), clock).BuildAsync();
        FakeDesktop desktop = new();
        EffectDispatcher dispatcher = new EffectDispatcher(log, clock).Register(new OpenProblemReportHandler(desktop, crashFile));

        await dispatcher.DispatchAsync(new OpenProblemReport(title, report), CancellationToken.None);

        report.HasCrash.ShouldBeTrue();
        string diagnostics = HttpUtility.ParseQueryString(new Uri(desktop.Opened.Single()).Query)[ProblemReportAddress.DiagnosticsField]!;
        diagnostics.ShouldBe(report.Fitted);
        string everything = string.Join('\n', report.Text, diagnostics, desktop.Opened.Single().Replace(Uri.EscapeDataString(title.Value), string.Empty, StringComparison.Ordinal));
        Seeded.Where(value => everything.Contains(value, StringComparison.OrdinalIgnoreCase)).ShouldBeEmpty();
        sink.Lines.ShouldContain(line => line.Contains("effect OpenProblemReport -> ProblemReportOutcome.Opened", StringComparison.Ordinal));
        sink.Lines.ShouldAllBe(line => !line.Contains("secret title", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RecordNoReleaseNoteText()
    {
        string changelog = $"## 0.10.0\n### Added\n- The Northwind order key opens {Name} in {Worktree} (#171)\n### Internal\n- {Prompt} (#170)\n";
        FakePackageVersions packages = new(["0.9.0", "0.10.0"]);
        packages.Notes["0.10.0"] = changelog;
        InMemoryState state = new();
        UpdateCheck updates = new(new ToolVersion("0.9.0"), UpdateChannel.Stable, () => true, state, packages, new PackagedNotes(new ToolVersion("0.9.0"), new FakePackagedReleaseNotes(), new DiagnosticLog(clock, [])), new Announcements(), clock);
        await updates.RunAsync(CancellationToken.None);
        await state.WriteLastRunAsync(ReleaseVersion("0.9.0"));
        StatusMessage shown = await new WhatsNewOnStart(new ToolVersion("0.10.0"), state, new PackagedNotes(new ToolVersion("0.10.0"), new FakePackagedReleaseNotes(changelog), log)).DecideAsync();
        await state.WriteLastRunAsync(ReleaseVersion("0.9.0"));
        await new WhatsNewOnStart(new ToolVersion("0.10.0"), state, new PackagedNotes(new ToolVersion("0.10.0"), new FakePackagedReleaseNotes($"{Name}: {Prompt}"), log)).DecideAsync();
        OwnProcess byHand = new(4242, FolderPath.From(@"C:\Users\me"), InstallKind.ByHand, UpdateChannel.Stable, FolderPath.From(@"C:\Users\me\Downloads\Cader"), new ProgramLocation.Missing(), new ProgramLocation.Missing());
        StartUpdateHandler update = new(new FakeWindowsTerminal(), new FakeDesktop(), new FakeFolders(), state, new TabScripts(@"C:\Users\me\.local\bin\claude.exe", @"C:\Users\me\Downloads\Cader\cader.exe", TestSettings.Current()), byHand);
        EffectDispatcher dispatcher = new EffectDispatcher(log, clock).Register(update);
        await dispatcher.DispatchAsync(new StartUpdate(ReleaseVersion("0.9.0"), ReleaseVersion("0.10.0")), CancellationToken.None);

        updates.Notes.Sections.ShouldNotBeEmpty("the check read the Northwind notes");
        shown.ShouldBeOfType<StatusMessage.UpdatedTo>();
        sink.Lines.ShouldContain(line => line.Contains("no readable release notes in the package of 0.10.0", StringComparison.Ordinal));
        sink.Lines.ShouldContain(line => line.Contains("effect StartUpdate -> UpdateByHandOutcome.Opened", StringComparison.Ordinal));
        string everything = string.Join('\n', sink.Lines);
        Seeded.Where(value => everything.Contains(value, StringComparison.OrdinalIgnoreCase)).ShouldBeEmpty();
    }

    [Fact]
    public void KeepTheWizardFilterOutOfTheLog()
    {
        FakeFolders folders = new FakeFolders().WithDirectory(Path.Combine(Repository, ".git"));
        WizardState opened = WizardState.Open(new RepositoryCatalogue(folders, TestSettings.Current(RepositoryRoot)), [], folders, TestSettings.For(RepositoryRoot), new WizardOrigin.Anywhere());
        WizardFilterWatch watch = WizardFilterWatch.Open(opened, log, clock);
        watch.ListFilled();
        const string typed = "Northwind.Orders";

        for (int length = 1; length <= typed.Length; length++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(90));
            watch.FilterChanged(typed[..length]);
        }

        sink.Lines.ShouldContain(line => line.Contains("wizard opened offering 1 repository", StringComparison.Ordinal));
        sink.Lines.ShouldContain(line => line.Contains("wizard filter first changed after 90 ms: LetterOrDigit, 1 character, list filled", StringComparison.Ordinal));
        string everything = string.Join('\n', sink.Lines);
        Seeded.Where(value => everything.Contains(value, StringComparison.OrdinalIgnoreCase)).ShouldBeEmpty();
        everything.ShouldNotContain("orders", Case.Insensitive);
    }

    [Fact]
    public async Task KeepAFailedStartsFolderOutOfTheLog()
    {
        children.Throw(request => request.WorkingDirectory == new WorkingFolder.At(Worktree), new Win32Exception(267, $"The directory name {Worktree} is invalid"));
        GitCli git = new(processes, "git", new FakeTimeProvider(Fixtures.Noon));

        foreach (int _ in Enumerable.Range(0, 2))
        {
            (await git.LocateAsync(Worktree, CancellationToken.None)).ShouldBe(new GitLocationRead.Failed());
        }

        sink.Lines.ShouldHaveSingleItem().ShouldContain("not started git rev-parse: Win32Exception (error 267)");
        string everything = string.Join('\n', sink.Lines);
        Seeded.Where(value => everything.Contains(value, StringComparison.OrdinalIgnoreCase)).ShouldBeEmpty();
    }

    [Fact]
    public async Task KeepAClearedLogsFolderOutOfTheLog()
    {
        FakeDiagnosticLogFiles files = new FakeDiagnosticLogFiles(Path.Combine(Repository, "cader.log")).WithCurrent(2_516_582).WithOlder(10_485_700);
        EffectDispatcher dispatcher = new EffectDispatcher(log, clock).Register(new ClearDiagnosticLogHandler(files, log));

        await dispatcher.DispatchAsync(new ClearDiagnosticLog(files.Read()), CancellationToken.None);

        IReadOnlyList<string> lines = sink.Lines;
        lines.Count.ShouldBe(2);
        lines[0].ShouldEndWith("diagnostic log cleared: 2 files, 13002282 bytes, 0 kept");
        lines[1].ShouldContain("effect ClearDiagnosticLog -> ClearDiagnosticLogOutcome.Cleared");
        string everything = string.Join('\n', lines);
        Seeded.Where(value => everything.Contains(value, StringComparison.OrdinalIgnoreCase)).ShouldBeEmpty();
    }

    [Fact]
    public void KeepWatchedFoldersOutOfTheLog()
    {
        FakeFolderChanges changes = new();
        changes.Refused.Add(FolderPath.From(Repository).Combine(".git"));
        RefreshSchedule schedule = new(() => RefreshInterval.Off, clock, new LaunchHold());
        using ChangeWatches watches = new(changes, schedule, schedule, new StaleRepositories(), log);

        watches.Follow(WatchPlan.For(TestSettings.For(RepositoryRoot), TestSettings.DefaultClaudeFolder, [FolderPath.From(Repository)]));
        changes.Raise(FolderPath.From(RepositoryRoot), new FolderChange("Northwind.Billing", FolderChangeKind.Created));
        changes.Raise(FolderPath.From(RepositoryRoot), new FolderChange(string.Empty, FolderChangeKind.Overflowed));

        sink.Lines.ShouldContain(line => line.EndsWith("watch Repository CouldNotStart", StringComparison.Ordinal));
        sink.Lines.ShouldContain(line => line.EndsWith("watch Root Overflowed", StringComparison.Ordinal));
        string everything = string.Join('\n', sink.Lines);
        Seeded.Where(value => everything.Contains(value, StringComparison.OrdinalIgnoreCase)).ShouldBeEmpty();
    }

    private static ReleaseVersion ReleaseVersion(string text)
    {
        Source191.Cader.Domain.ReleaseVersion.TryParse(text, out ReleaseVersion? version).ShouldBeTrue();

        return version;
    }

    private async Task RunTheDailyFlowsAsync()
    {
        ClaudeCli claude = new(processes, Claude);
        GitCli git = new(processes, "git", new FakeTimeProvider(Fixtures.Noon));
        CrashRecorder crashes = new(log, new PerformanceCounts(counts, refreshes, new StallCounts(), new DurationSample(), new OwnProcessMeter(new FakeProcessRegistry(), Environment.ProcessId)), crashFile, clock);

        SessionListing listing = await LoadTheSessionsAsync(claude);
        await OpenATabAsync(claude, git, listing);
        await StartASessionWithAPromptAsync(claude, git);
        await RemoveADirtyWorktreeAsync(git);
        await ScanSlowlyAsync(git);
        await FailALoadAsync();
        await RenameAnAccountAsync(claude, git);
        await Should.ThrowAsync<InvalidOperationException>(() => crashes.GuardAsync(() => throw new InvalidOperationException($"{Name} in {Worktree} stopped: {Prompt}")));
    }

    private async Task<SessionListing> LoadTheSessionsAsync(ClaudeCli claude)
    {
        SessionListing listing = await Attempt.RunAsync(log, FailureSite.Load, CodeName.For(typeof(SessionsViewState)), () => claude.ListSessionsAsync(CancellationToken.None), _ => SessionListing.Empty);

        listing.Sessions.Single().Name.ShouldBe(Listed.As(Name));

        return listing;
    }

    private async Task OpenATabAsync(ClaudeCli claude, GitCli git, SessionListing listing)
    {
        Session.Background session = listing.Sessions.OfType<Session.Background>().Single();

        Outcome outcome = await Dispatcher(claude, git).DispatchAsync(new OpenTabForSession(session, new LiveTab.None()), CancellationToken.None);

        outcome.ShouldBeOfType<OpenTabOutcome.Opened>();
    }

    /// <summary>The login is read, remembered under its number and renamed, with the log on.</summary>
    private async Task RenameAnAccountAsync(ClaudeCli claude, GitCli git)
    {
        await accounts.RefreshStaleAsync(anyUnseen: false);
        KnownAccount remembered = accounts.Accounts().Single().Account;

        Outcome outcome = await Dispatcher(claude, git).DispatchAsync(new RenameAccount(remembered, AccountLabel.From(Label)), CancellationToken.None);

        outcome.ShouldBeOfType<RenameAccountOutcome.Renamed>();
    }

    private EffectDispatcher Dispatcher(ClaudeCli claude, GitCli git)
    {
        InMemoryState store = new();
        LaunchService launches = new(claude, git, new BaseUpdater(git, new BaseFetches(git, clock)), store, store, store, new WorktreeIncludeCopier(git), clock, new LaunchProgress(), new Source191.Cader.Application.Diagnostics.DiagnosticLog(clock, []));
        EffectPorts ports = new(claude, git, new FakeProcessRegistry(), new FakeTranscripts(), new FakeWindowsTerminal(), store, store, store, clock, new FakeClipboard(), new FakeDesktop(), new FakeEditorLocator(), new FakeFolders(), new FakeCrashFile(), new FakeDiagnosticLogFiles(), store);

        return Composition.Handlers(ports, launches, new LaunchProgress(), new LaunchHold(), new TabScripts(Claude, OwnExecutable, TestSettings.Current()), TestSettings.Current(), accounts, new OwnProcess(4242, FolderPath.From(@"C:\Users\me"), InstallKind.Winget, UpdateChannel.Stable, FolderPath.From(@"C:\Users\me\AppData\Local\Microsoft\WinGet\Packages\Source191.Cader_winget"), new ProgramLocation.Missing(), new ProgramLocation.Missing()), log, DiagnosticLogFile, new WorktreeRemover(git, store, new FakeFolders(), TestSettings.Current(), clock));
    }

    private async Task StartASessionWithAPromptAsync(ClaudeCli claude, GitCli git)
    {
        EffectDispatcher dispatcher = Dispatcher(claude, git);
        PlannedWorktree worktree = PlannedWorktree.For(FolderPath.From(WorktreeRoot), FolderPath.From(Repository), WorktreeSlug.From(Branch));
        LaunchPlan plan = new(FolderPath.From(Repository), SessionName.From(Name), new LaunchPlace.NewWorktree(worktree), WorktreeBase.RemoteDefault, new RepositoryChoice("Northwind.Orders", FolderPath.From(Repository), IsRepository: true), BeforeBranching.Fetch) { Description = new OptionalDescription.Given(SessionDescription.From(Description)) };

        Outcome outcome = await dispatcher.DispatchAsync(new StartSession(plan), CancellationToken.None);
        Outcome described = await dispatcher.DispatchAsync(new DescribeSession(JobId.From(Job), new ListedName.Named(SessionName.From(Name)), new OptionalDescription.Given(SessionDescription.From(Description))), CancellationToken.None);

        described.ShouldBeOfType<DescribeSessionOutcome.Described>();
        outcome.ShouldBeOfType<StartSessionOutcome.StartedAndOpened>();
    }

    private async Task RemoveADirtyWorktreeAsync(GitCli git)
    {
        string message = await Attempt.RunAsync(log, FailureSite.Effect, CodeName.For(typeof(RemoveWorktree)), async () =>
        {
            await git.RemoveWorktreeAsync(Repository, Worktree, force: false, CancellationToken.None);
            return "removed";
        }, exception => exception.Message);

        message.ShouldContain("modified or untracked");
    }

    private async Task ScanSlowlyAsync(GitCli git)
    {
        FakeFolders folders = new FakeFolders().WithDirectory(Path.Combine(Repository, ".git", "objects")).WithDirectory(Worktree);
        using PullRequestCatalogue pullRequests = new(git, new FakePullRequests(), clock, refreshes);
        WorktreeInventory inventory = new(git, folders, TestSettings.Current(@"C:\Users\me\source\repos"), pullRequests, new OriginPruner(git, clock, log), new StaleRepositories(), clock, log);
        children.Answer(request => request.Arguments.Contains("--porcelain"), new ProcessResult(0, $"worktree {Repository}\nHEAD a\nbranch refs/heads/main\n\nworktree {Worktree}\nHEAD b\nbranch refs/heads/{Branch}\n", string.Empty));
        children.OnRun = _ => clock.Advance(TimeSpan.FromSeconds(4));
        try
        {
            IReadOnlyList<WorktreeRow> rows = await refreshes.TimeAsync(RefreshPart.WorktreesScan, () => inventory.ScanAsync(new RecordedProgress<ScanProgress>(), CancellationToken.None));
            rows.ShouldNotBeEmpty("the scan read the Northwind fixtures");
        }
        finally
        {
            children.OnRun = _ => { };
        }
    }

    private async Task FailALoadAsync()
    {
        await Attempt.RunAsync<int>(log, FailureSite.Load, CodeName.For(typeof(SessionsViewState)), () => throw new InvalidOperationException($"Could not read {Repository} for {Name}"), _ => 0);
    }

    public void Dispose() => accounts.Dispose();
}