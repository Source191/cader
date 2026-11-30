using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.PullRequests;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.ReadmeScene.Tests;

public sealed class SceneProcessRunnerShould
{
    private const string Home = @"C:\ReadmeDemo\me";
    private static readonly SceneExecutables Executables = new(@"C:\ReadmeDemo\bin\readme-scene.exe", @"C:\ReadmeDemo\bin\gh.exe", @"C:\ReadmeDemo\bin\az.cmd", @"C:\Users\me\AppData\Local\Microsoft\WindowsApps\wt.exe", "readme-scene");

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 11, 4, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeProcessRunner others = new();
    private readonly SceneProcessRunner runner;
    private readonly ClaudeCli claude;

    public SceneProcessRunnerShould()
    {
        Scene scene = SceneFile.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "scene.json")));
        others.AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
        runner = new SceneProcessRunner(new SceneListing(scene, new SceneLayout(Home), clock), new ScenePullRequests(scene, clock), Executables, others);
        claude = new ClaudeCli(runner, Executables.Claude);
    }

    [Fact]
    public async Task AnswerTheAgentsListing()
    {
        SessionListing listing = await claude.ListSessionsAsync(TestContext.Current.CancellationToken);

        Session waiting = listing.Sessions.Single(session => session.Name == new ListedName.Named(SessionName.From("fix-tax-rounding")));
        waiting.ShouldBeOfType<Session.Background>();
        waiting.State.ShouldBe(DisplayState.NeedsInput);
        waiting.WaitingFor.ShouldBe(new WaitingReason.Given("permission to run dotnet test"));
        waiting.WorkingDirectory.ShouldBe(FolderPath.From(@"C:\ReadmeDemo\me\source\worktrees\Northwind.Orders-fix-tax-rounding"));
        waiting.StartedAt.ShouldBe(clock.GetUtcNow().AddMinutes(-95));
        listing.Sessions.Count.ShouldBe(8);
        listing.Sessions.Single(session => session.Name == new ListedName.Named(SessionName.From("explore-reporting"))).ShouldBeOfType<Session.Interactive>()
            .WorkingDirectory.ShouldBe(FolderPath.From(@"C:\ReadmeDemo\me\source\repos\Northwind.Portal"));
        listing.Sessions.Select(session => session.State.Kind).Distinct().Count().ShouldBe(6);
        listing.AutomatedRuns.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task NameEverySessionsTranscript()
    {
        SceneListing sceneListing = new(SceneFile.Read(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "scene.json"), TestContext.Current.CancellationToken)), new SceneLayout(Home), clock);
        ClaudeCli sceneClaude = new(new SceneProcessRunner(sceneListing, new ScenePullRequests(SceneFile.Read("""{ "claudeVersion": "2.1.316" }"""), clock), Executables, others), Executables.Claude);

        SessionListing listing = await sceneClaude.ListSessionsAsync(TestContext.Current.CancellationToken);

        sceneListing.SessionIds().ShouldBe(listing.Sessions.Select(session => session.SessionId.Value), ignoreOrder: true);
    }

    [Fact]
    public async Task AnswerTheLoginWithTheScenesLoggedInAccount()
    {
        ClaudeLogin login = await claude.LoginAsync(TestContext.Current.CancellationToken);

        login.ShouldBe(new ClaudeLogin.LoggedIn(OrganisationId.From("6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91"), "dev@northwind.example", "Northwind Traders"));
    }

    [Fact]
    public async Task AnswerNoLoginWithoutALoggedInAccount()
    {
        Scene scene = SceneFile.Read("""{ "claudeVersion": "2.1.316", "accounts": [ { "label": "work", "email": "dev@northwind.example", "organisation": "Northwind Traders", "organisationId": "6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91" } ] }""");
        ClaudeCli loggedOut = new(new SceneProcessRunner(new SceneListing(scene, new SceneLayout(Home), clock), new ScenePullRequests(scene, clock), Executables, others), Executables.Claude);

        (await loggedOut.LoginAsync(TestContext.Current.CancellationToken)).ShouldBe(new ClaudeLogin.LoggedOut());
    }

    [Fact]
    public void OwnEachSessionWithAnAccountByItsOrganisation()
    {
        SceneListing sceneListing = new(SceneFile.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "scene.json"))), new SceneLayout(Home), clock);

        IReadOnlyDictionary<string, string> owners = sceneListing.Owners();

        owners.Count.ShouldBe(6);
        owners.Values.Distinct().ShouldBe(["6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91", "0b9d4e2f-7a6c-4f3e-8d1b-5c2a9e7f4b60"], ignoreOrder: true);
    }

    [Fact]
    public async Task AnswerTheClaudeVersion()
    {
        ClaudeVersionReport version = await claude.VersionAsync(TestContext.Current.CancellationToken);

        version.ShouldBe(new ClaudeVersionReport.Printed("2.1.316"));
    }

    [Fact]
    public async Task ListAStartedSessionNextTime()
    {
        FolderPath folder = FolderPath.From(@"C:\ReadmeDemo\me\source\worktrees\Northwind.Inventory-add-stock-alerts");

        StartResult started = await claude.StartBackgroundAsync(folder, SessionName.From("add-stock-alerts"), new OpeningPrompt.Text("Email the buyer when stock runs low"), TestContext.Current.CancellationToken);
        SessionListing first = await claude.ListSessionsAsync(TestContext.Current.CancellationToken);
        SessionListing second = await claude.ListSessionsAsync(TestContext.Current.CancellationToken);

        JobId jobId = started.ShouldBeOfType<StartResult.Started>().JobId;
        Session.Background starting = first.Sessions.OfType<Session.Background>().Single(session => session.JobId == jobId);
        starting.State.ShouldBeOfType<DisplayState.Starting>();
        starting.WorkingDirectory.ShouldBe(folder);
        second.Sessions.OfType<Session.Background>().Single(session => session.JobId == jobId).State.ShouldBe(DisplayState.Working);
    }

    [Fact]
    public async Task AnswerGitHubPullRequests()
    {
        GitHubPullRequests gitHub = new(runner, new ProgramLocation.Found(Executables.GitHub));

        PullRequestListing listing = await gitHub.ListAsync(
            new RemoteRepository.GitHub(SceneFile.DemoOwner, "Northwind.Orders"),
            FolderPath.From(@"C:\ReadmeDemo\me\source\worktrees\Northwind.Orders-fix-tax-rounding"),
            BranchName.From("fix-tax-rounding"),
            TestContext.Current.CancellationToken);

        PullRequest pullRequest = listing.ShouldBeOfType<PullRequestListing.Listed>().PullRequests.ShouldHaveSingleItem().PullRequest;
        pullRequest.Number.ShouldBe(142);
        pullRequest.State.ShouldBe(PullRequestState.Open);
        pullRequest.Host.ShouldBe(PullRequestHost.GitHub);
    }

    [Fact]
    public async Task AnswerAzureDevOpsPullRequests()
    {
        AzureDevOpsPullRequests azureDevOps = new(runner, new ProgramLocation.Found(Executables.AzureDevOps));

        PullRequestListing listing = await azureDevOps.ListAsync(
            new RemoteRepository.AzureDevOps(SceneFile.DemoOwner, "Northwind", "Northwind.Billing"),
            FolderPath.From(@"C:\ReadmeDemo\me\source\worktrees\Northwind.Billing-invoice-pdf-export"),
            BranchName.From("invoice-pdf-export"),
            TestContext.Current.CancellationToken);

        PullRequest pullRequest = listing.ShouldBeOfType<PullRequestListing.Listed>().PullRequests.ShouldHaveSingleItem().PullRequest;
        pullRequest.Number.ShouldBe(318);
        pullRequest.State.ShouldBe(PullRequestState.Draft);
        pullRequest.Host.ShouldBe(PullRequestHost.AzureDevOps);
    }

    [Fact]
    public async Task AnswerARepositorysPullRequestsWithTheirOwnBranches()
    {
        GitHubPullRequests gitHub = new(runner, new ProgramLocation.Found(Executables.GitHub));
        AzureDevOpsPullRequests azureDevOps = new(runner, new ProgramLocation.Found(Executables.AzureDevOps));

        PullRequestListing orders = await gitHub.ListRepositoryAsync(new RemoteRepository.GitHub(SceneFile.DemoOwner, "Northwind.Orders"), FolderPath.From(@"C:\ReadmeDemo\me\source\repos\Northwind.Orders"), TestContext.Current.CancellationToken);
        PullRequestListing billing = await azureDevOps.ListRepositoryAsync(new RemoteRepository.AzureDevOps(SceneFile.DemoOwner, "Northwind", "Northwind.Billing"), FolderPath.From(@"C:\ReadmeDemo\me\source\repos\Northwind.Billing"), TestContext.Current.CancellationToken);

        orders.ShouldBeOfType<PullRequestListing.Listed>().PullRequests.Select(listed => (listed.Branch.Value, listed.PullRequest.Number)).ShouldBe([("fix-tax-rounding", 142), ("orders-api-v2", 128)]);
        billing.ShouldBeOfType<PullRequestListing.Listed>().PullRequests.Select(listed => (listed.Branch.Value, listed.PullRequest.Number)).ShouldBe([("invoice-pdf-export", 318), ("retry-payment-webhook", 305)]);
    }

    [Fact]
    public void DescribeTheSessionsThatHaveADescription()
    {
        SceneListing sceneListing = new(SceneFile.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "scene.json"))), new SceneLayout(Home), clock);

        DescribedSession described = sceneListing.Descriptions().ShouldHaveSingleItem();

        described.Description.ShouldBe(SessionDescription.From("Round each line's VAT half up, then add, to match the printed invoice"));
        described.LastListed.ShouldBe(clock.GetUtcNow());
    }

    [Fact]
    public async Task RefuseEveryOtherClaudeCommand()
    {
        await Should.ThrowAsync<ClaudeCliException>(() => claude.StopAsync(JobId.From("1a2b3c4d"), TestContext.Current.CancellationToken));
        await Should.ThrowAsync<ClaudeCliException>(() => claude.RemoveAsync(JobId.From("1a2b3c4d"), TestContext.Current.CancellationToken));
        (await claude.AttachAsync(JobId.From("1a2b3c4d"), TestContext.Current.CancellationToken)).ShouldNotBe(0);

        others.CapturedRequests.ShouldBeEmpty();
        others.InteractiveRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task SendEveryTabToTheScenesOwnWindow()
    {
        ProcessRequest newTab = new(Executables.Terminal, ["-w", "0", "new-tab", "--title", "stock-alerts"], WorkingFolder.Inherit);

        await runner.RunAsync(newTab, TestContext.Current.CancellationToken);

        others.CapturedRequests.ShouldHaveSingleItem().Arguments.ShouldBe(["-w", Executables.WindowName, "new-tab", "--title", "stock-alerts"]);
    }

    /// <summary>The scene's remotes are made up, so a fetch from one is answered as done and never reaches the network; a fetch from the repository itself (Pull's fast-forward) is real.</summary>
    [Fact]
    public async Task AnswerAFetchFromARemoteWithoutTheNetwork()
    {
        ProcessRequest fetch = new(@"C:\Program Files\Git\cmd\git.exe", ["fetch", "origin", "+refs/heads/main:refs/remotes/origin/main"], new WorkingFolder.At(@"C:\ReadmeDemo\me\source\repos\Northwind.Inventory"));
        ProcessRequest local = new(@"C:\Program Files\Git\cmd\git.exe", ["fetch", ".", "refs/remotes/origin/main:refs/heads/main"], new WorkingFolder.At(@"C:\ReadmeDemo\me\source\repos\Northwind.Inventory"));

        ProcessResult fetched = await runner.RunAsync(fetch, TestContext.Current.CancellationToken);
        await runner.RunAsync(local, TestContext.Current.CancellationToken);

        fetched.ExitCode.ShouldBe(0);
        others.CapturedRequests.ShouldHaveSingleItem().ShouldBe(local);
    }

    /// <summary>The prune a scan starts asks origin for its branches, so it is answered as done too, and the scene's origin row stays.</summary>
    [Fact]
    public async Task AnswerAPruneOfOriginWithoutTheNetwork()
    {
        ProcessRequest prune = new(@"C:\Program Files\Git\cmd\git.exe", ["remote", "prune", "origin"], new WorkingFolder.At(@"C:\ReadmeDemo\me\source\repos\Northwind.Inventory"));

        ProcessResult pruned = await runner.RunAsync(prune, TestContext.Current.CancellationToken);

        pruned.ExitCode.ShouldBe(0);
        others.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task HandEveryOtherProgramToTheRealRunner()
    {
        ProcessRequest git = new(@"C:\Program Files\Git\cmd\git.exe", ["status"], WorkingFolder.Inherit);

        await runner.RunAsync(git, TestContext.Current.CancellationToken);

        others.CapturedRequests.ShouldHaveSingleItem().ShouldBe(git);
    }
}