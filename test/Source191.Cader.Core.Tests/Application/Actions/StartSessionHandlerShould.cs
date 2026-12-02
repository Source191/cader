using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Core.Tests.Application.Launch;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class StartSessionHandlerShould
{
    private const string Claude = @"C:\Users\me\.local\bin\claude.exe";
    private const string OwnExecutable = @"C:\Users\me\.dotnet\tools\cader.exe";
    private const string Repository = @"C:\repos\Northwind.Orders";
    private const string Worktree = @"C:\repos\Northwind.Orders-fix-flaky-tests";
    private const string Started = "Starting background service…\nbackgrounded · 81cdb0f9 · Fix flaky tests (idle — send a prompt to start)\n";
    private const string Listing = """[{"pid":1,"id":"81cdb0f9","cwd":"C:\\repos\\Northwind.Orders","kind":"background","startedAt":1,"sessionId":"sess-1","name":"Fix flaky tests","status":"idle","state":"blocked"}]""";

    private readonly FakeProcessRunner processes = new FakeProcessRunner()
        .AnswerAll(new ProcessResult(0, string.Empty, string.Empty))
        .Answer(request => request.FileName == Claude && request.Arguments.Contains("--bg"), new ProcessResult(0, Started, string.Empty))
        .Answer(request => request.FileName == Claude && request.Arguments.Contains("agents"), new ProcessResult(0, Listing, string.Empty));
    private readonly FakeWindowsTerminal terminal = new();
    private readonly HeardProgress progress = new();
    private readonly LaunchHold hold = new();
    private readonly InMemoryState store = new();
    private readonly FakeProcessRegistry registry = new();

    private static LaunchPlan Plan => new(
        FolderPath.From(Repository), SessionName.From("Fix flaky tests"), new LaunchPlace.CurrentBranch(),
        WorktreeBase.RemoteDefault, new OpeningPrompt.None(), new RepositoryChoice("Northwind.Orders", FolderPath.From(Repository), IsRepository: true), BeforeBranching.Fetch);

    private StartSessionHandler Handler
    {
        get
        {
            GitCli git = new(processes, "git", TimeProvider.System);
            FakeTimeProvider clock = new(Fixtures.Noon);
            Source191.Cader.Application.Diagnostics.DiagnosticLog log = new(clock, []);
            LaunchService service = new(new ClaudeCli(processes, Claude), git, new BaseUpdater(git, new BaseFetches(git, clock)), store, store, store, new WorktreeIncludeCopier(git), clock, progress, log);
            OpenTabHandler tabs = new(store, registry, terminal, clock, new TabScripts(Claude, OwnExecutable));

            return new StartSessionHandler(service, new LaunchDrafts(store, clock, log), tabs, terminal, new TabScripts(Claude, OwnExecutable), progress, hold);
        }
    }

    [Fact]
    public async Task OpenTheNewSessionInItsOwnTab()
    {
        Outcome outcome = await Handler.HandleAsync(new StartSession(Plan), CancellationToken.None);

        outcome.ShouldBe(new StartSessionOutcome.StartedAndOpened("Fix flaky tests", JobId.From("81cdb0f9"), new OpenTabOutcome.Opened(Listed.As("Fix flaky tests"), "Red", ColourReused: false), new BaseUpdate.Current()));
        TabLaunch tab = terminal.Opened.Single();
        tab.Title.ShouldBe("Fix flaky tests");
        tab.Script.ShouldContain($"& '{Claude}' 'attach' '81cdb0f9'");
    }

    [Fact]
    public async Task ReportOpeningTheTabAsTheLastStep()
    {
        List<(LaunchStep Step, int TabsOpened)> heard = [];
        progress.OnStep = step => heard.Add((step, terminal.Opened.Count));

        await Handler.HandleAsync(new StartSession(Plan), CancellationToken.None);

        LaunchSteps steps = LaunchSteps.WithoutANewWorktree(Plan.Name);
        heard.Select(step => step.Step).ShouldBe([LaunchStep.None, steps.Step(LaunchStage.StartingClaude), steps.Step(LaunchStage.OpeningTab)]);
        heard[^1].ShouldBe((new LaunchStep(Plan.Name, LaunchStage.OpeningTab, 2, 2, new LaunchBase.None()), 0));
    }

    [Fact]
    public async Task OpenTheTabFromTheJobId()
    {
        await Handler.HandleAsync(new StartSession(InANewWorktree), CancellationToken.None);

        TabRegistration registration = (await store.ReadTabsAsync()).Single();
        registration.Owner.ShouldBe(new TabOwner.ForJob(JobId.From("81cdb0f9")));
        registration.Claim.ShouldBe(new TabClaim.Pending());
        TabLaunch tab = terminal.Opened.Single();
        tab.Title.ShouldBe("Fix flaky tests");
        tab.StartingDirectory.ShouldBe(FolderPath.From(Worktree));
        tab.Colour.ShouldBe(registration.Colour);
        tab.Script.ShouldContain($"'claim-tab' '{registration.Id:N}'");
        tab.Script.ShouldContain($"& '{Claude}' 'attach' '81cdb0f9'");
    }

    [Fact]
    public async Task TakeAColourNoLiveTabUses()
    {
        DateTimeOffset started = Fixtures.Noon.AddMinutes(-5);
        registry.Running(4000, started);
        await store.WriteTabAsync(TabRegistration.Pending(new TabOwner.ForSession(SessionId.From("sess-2")), TabPalette.Default[0], started).ClaimedBy(4000, started));

        Outcome outcome = await Handler.HandleAsync(new StartSession(Plan), CancellationToken.None);

        outcome.ShouldBeOfType<StartSessionOutcome.StartedAndOpened>().Tab.ShouldBe(new OpenTabOutcome.Opened(Listed.As("Fix flaky tests"), TabPalette.Default[1].Name, ColourReused: false));
        terminal.Opened.Single().Colour.ShouldBe(TabPalette.Default[1]);
    }

    [Fact]
    public async Task OpenTheTabWhenTheJobIsNotListedYet()
    {
        processes.Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, "[]", string.Empty));

        Outcome outcome = await Handler.HandleAsync(new StartSession(Plan), CancellationToken.None);

        outcome.ShouldBe(new StartSessionOutcome.StartedAndOpened("Fix flaky tests", JobId.From("81cdb0f9"), new OpenTabOutcome.Opened(Listed.As("Fix flaky tests"), "Red", ColourReused: false), new BaseUpdate.Current()));
        terminal.Opened.ShouldHaveSingleItem().Script.ShouldContain($"& '{Claude}' 'attach' '81cdb0f9'");
    }

    [Fact]
    public async Task CarryAFailedFetchOnTheOpenedSession()
    {
        OriginCannotBeFetched();

        Outcome outcome = await Handler.HandleAsync(new StartSession(InANewWorktree), CancellationToken.None);

        StartSessionOutcome.StartedAndOpened opened = outcome.ShouldBeOfType<StartSessionOutcome.StartedAndOpened>();
        opened.Update.ShouldBe(new BaseUpdate.NotFetched(RemoteBranch.From("origin/main"), $"git fetch origin +refs/heads/main:refs/remotes/origin/main failed: {Unreachable}"));
        terminal.Opened.ShouldHaveSingleItem();
    }

    private const string Unreachable = "fatal: unable to access 'https://github.com/northwind/Northwind.Orders.git/': Could not resolve host: github.com";

    private static LaunchPlan InANewWorktree => Plan with
    {
        Directory = FolderPath.From(Worktree),
        Place = new LaunchPlace.NewWorktree(new PlannedWorktree(FolderPath.From(Worktree), BranchName.From("fix-flaky-tests"))),
    };

    private void OriginCannotBeFetched()
    {
        processes
            .Answer(request => request.Arguments.Contains("symbolic-ref"), new ProcessResult(0, "origin/main\n", string.Empty))
            .Answer(request => request.Arguments is ["fetch", "origin", ..], new ProcessResult(128, string.Empty, Unreachable));
    }

    [Fact]
    public async Task OpenTheSessionsOwnTabToAcceptTrustWhenTheWorkspaceIsNotTrusted()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Workspace not trusted. Run `claude` once and accept the trust prompt, then retry."));
        await store.WriteTabAsync(TabRegistration.Pending(new TabOwner.ForJob(JobId.From("0a1b2c3d")), TabPalette.Red, Fixtures.Noon));

        Outcome outcome = await Handler.HandleAsync(new StartSession(Plan), CancellationToken.None);

        LaunchDraft kept = (await store.ReadDraftsAsync()).ShouldHaveSingleItem();
        outcome.ShouldBe(new StartSessionOutcome.NotTrusted(FolderPath.From(Repository), "Fix flaky tests", new SavedDraft.Saved(kept.Id)));
        TabLaunch tab = terminal.Opened.Single();
        tab.Title.ShouldBe("Fix flaky tests");
        tab.Colour.ShouldBe(TabPalette.Blue);
        tab.StartingDirectory.Value.ShouldBe(Repository);
        tab.Script.ShouldContain($"& '{Claude}' '/exit'");
        tab.Script.ShouldContain($"& '{OwnExecutable}' 'start-draft' '{kept.Id.Value}'");
        (await store.ReadTabsAsync()).Count.ShouldBe(1, customMessage: "the trust tab is not registered");
    }

    [Fact]
    public async Task OpenThePlainTrustTabWhenTheDraftCannotBeSaved()
    {
        store.FailNextDraftWrite(new IOException("the state folder refused"));
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Workspace not trusted. Run `claude` once and accept the trust prompt, then retry."));

        Outcome outcome = await Handler.HandleAsync(new StartSession(Plan), CancellationToken.None);

        outcome.ShouldBe(new StartSessionOutcome.NotTrusted(FolderPath.From(Repository), "Fix flaky tests", new SavedDraft.NotSaved()));
        TabLaunch tab = terminal.Opened.Single();
        tab.Title.ShouldBe("Trust Northwind.Orders");
        tab.Colour.ShouldBe(TabPalette.Green);
        tab.Script.ShouldNotContain("start-draft");
    }

    [Fact]
    public async Task SayWhyAStartFailedAndKeepTheDraft()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "supervisor not running"));

        Outcome outcome = await Handler.HandleAsync(new StartSession(Plan with { OpeningPrompt = new OpeningPrompt.Text("Fix the flaky tests") }), CancellationToken.None);

        LaunchDraft kept = (await store.ReadDraftsAsync()).ShouldHaveSingleItem();
        kept.Prompt.ShouldBe("Fix the flaky tests");
        outcome.ShouldBe(new StartSessionOutcome.Failed("supervisor not running", new SavedDraft.Saved(kept.Id)));
        terminal.Opened.ShouldBeEmpty();
    }

    [Fact]
    public async Task SaveTheDraftBeforeClaudeCodeIsAsked()
    {
        int draftsWhenAsked = -1;
        processes.Answer(request => request.Arguments.Contains("--bg") && Counted(out draftsWhenAsked), new ProcessResult(0, Started, string.Empty));

        await Handler.HandleAsync(new StartSession(Plan), CancellationToken.None);

        draftsWhenAsked.ShouldBe(1);
    }

    [Fact]
    public async Task ForgetTheDraftOnceTheSessionHasStarted()
    {
        await Handler.HandleAsync(new StartSession(Plan), CancellationToken.None);

        (await store.ReadDraftsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task ForgetTheDraftThePlanReplaces()
    {
        LaunchDraft shown = Plan.Draft(DraftId.New(), Fixtures.Noon) with { Folder = FolderPath.From(@"C:\repos\Northwind.Billing") };
        await store.WriteDraftAsync(shown);
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "supervisor not running"));

        await Handler.HandleAsync(new StartSession(Plan with { ReplacesDraft = new PriorDraft.Shown(shown.Id) }), CancellationToken.None);

        (await store.ReadDraftsAsync()).ShouldHaveSingleItem().Id.ShouldNotBe(shown.Id);
    }

    private bool Counted(out int drafts)
    {
#pragma warning disable RS0030 // The fake process runner asks this synchronously; the in-memory store answers at once.
        drafts = store.ReadDraftsAsync().GetAwaiter().GetResult().Count;
#pragma warning restore RS0030
        return true;
    }

    [Fact]
    public async Task StartInTheWorktreeTheWizardWasFixedTo()
    {
        LaunchPlan inWorktree = Plan with { Directory = FolderPath.From(Worktree), Repository = new RepositoryChoice("Northwind.Orders-fix-flaky-tests", FolderPath.From(Worktree), IsRepository: true) };

        Outcome outcome = await Handler.HandleAsync(new StartSession(inWorktree), CancellationToken.None);

        processes.CapturedRequests.Single(request => request.Arguments.Contains("--bg")).WorkingDirectory.ShouldBe(new WorkingFolder.At(Worktree));
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("worktree"));
        outcome.ShouldBeOfType<StartSessionOutcome.StartedAndOpened>().Name.ShouldBe("Fix flaky tests");
    }

    [Fact]
    public async Task PropagateARefusedTrustTab()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Workspace not trusted. Run `claude` once and accept the trust prompt, then retry."));
        terminal.FailTheOpenWith = new TerminalException("wt refused");

        await Should.ThrowAsync<TerminalException>(() => Handler.HandleAsync(new StartSession(Plan), CancellationToken.None));

        processes.CapturedRequests.ShouldContain(request => request.Arguments.Contains("--bg"));
    }

    [Fact]
    public async Task HoldRefreshesWhileItLaunches()
    {
        bool heldWhileStarting = false;
        processes.WhileRunning = request =>
        {
            heldWhileStarting |= request.Arguments.Contains("--bg") && hold.IsHeld;
            return Task.CompletedTask;
        };

        await Handler.HandleAsync(new StartSession(Plan), CancellationToken.None);

        heldWhileStarting.ShouldBeTrue();
        hold.IsHeld.ShouldBeFalse("the hold ends with the launch");
    }

    [Fact]
    public async Task ReleaseTheHoldAfterAFailedLaunch()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "supervisor not running"));

        Outcome outcome = await Handler.HandleAsync(new StartSession(Plan), CancellationToken.None);

        outcome.ShouldBeOfType<StartSessionOutcome.Failed>();
        hold.IsHeld.ShouldBeFalse();
    }

    [Fact]
    public async Task ReleaseTheHoldWhenTheLaunchThrows()
    {
        processes.Throw(request => request.Arguments.Contains("--bg"), new ProcessTimedOutException("claude.exe", TimeSpan.FromSeconds(60)));

        await Should.ThrowAsync<ProcessTimedOutException>(() => Handler.HandleAsync(new StartSession(Plan), CancellationToken.None));

        hold.IsHeld.ShouldBeFalse();
    }

    [Fact]
    public async Task ForgetAnEarlierLaunchsStepAsItBegins()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "supervisor not running"));
        await Handler.HandleAsync(new StartSession(InANewWorktree), CancellationToken.None);
        LaunchStep? beforeAnyStep = null;
        processes.WhileRunning = request =>
        {
            beforeAnyStep ??= progress.Latest;
            return Task.CompletedTask;
        };

        await Handler.HandleAsync(new StartSession(InANewWorktree), CancellationToken.None);

        beforeAnyStep.ShouldBe(LaunchStep.None, "a retry under the same name shows its plain words until its own first step, never the failed launch's last");
    }
}