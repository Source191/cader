using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Launch;

public sealed class LaunchServiceShould
{
    private const string Claude = @"C:\Users\me\.local\bin\claude.exe";
    private const string Started = "Starting background service…\nbackgrounded · 81cdb0f9 · Fix flaky tests (idle — send a prompt to start)\n";

    private static readonly RepositoryChoice Repository = new("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders"), IsRepository: true);

    private readonly FakeProcessRunner processes = new FakeProcessRunner()
        .AnswerAll(new ProcessResult(0, string.Empty, string.Empty))
        .Answer(request => request.FileName == Claude && request.Arguments.Contains("--bg"), new ProcessResult(0, Started, string.Empty))
        .Answer(request => request.FileName == "git" && request.Arguments.Contains("symbolic-ref"), new ProcessResult(0, "origin/main\n", string.Empty));

    private readonly InMemoryState store = new();
    private readonly HeardProgress progress = new();
    private readonly DiagnosticLog log = new(new FakeTimeProvider(Fixtures.Noon), []);

    private LaunchService Service
    {
        get
        {
            GitCli git = new(processes, "git", new FakeTimeProvider(Fixtures.Noon));
            return new LaunchService(new ClaudeCli(processes, Claude), git, new BaseUpdater(git, new BaseFetches(git, new FakeTimeProvider(Fixtures.Noon))), store, store, store, new WorktreeIncludeCopier(git), new FakeTimeProvider(Fixtures.Noon), progress, log);
        }
    }

    private LaunchService ServiceWith(FakeWorktreeIncludeCopier copier)
    {
        GitCli git = new(processes, "git", new FakeTimeProvider(Fixtures.Noon));
        return new LaunchService(new ClaudeCli(processes, Claude), git, new BaseUpdater(git, new BaseFetches(git, new FakeTimeProvider(Fixtures.Noon))), store, store, store, copier, new FakeTimeProvider(Fixtures.Noon), progress, log);
    }

    private static readonly PlannedWorktree FlakyTests = new(FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-flaky-tests"), BranchName.From("fix-flaky-tests"));

    private static LaunchPlan CurrentBranch => new(
        Repository.Path, SessionName.From("Fix flaky tests"), new LaunchPlace.CurrentBranch(),
        WorktreeBase.RemoteDefault, Repository, BeforeBranching.Fetch);

    private static LaunchPlan NewWorktree => CurrentBranch with
    {
        Directory = FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-flaky-tests"),
        Place = new LaunchPlace.NewWorktree(FlakyTests),
    };

    [Fact]
    public async Task StartTheSessionInTheRepositoryForACurrentBranchPlan()
    {
        LaunchOutcome outcome = await Service.LaunchAsync(CurrentBranch, CancellationToken.None);

        outcome.ShouldBeAssignableTo<LaunchOutcome.Started>().ShouldNotBeNull().JobId.ShouldBe(JobId.From("81cdb0f9"));
        ProcessRequest start = processes.CapturedRequests.Single(request => request.Arguments.Contains("--bg"));
        start.WorkingDirectory.ShouldBe(new WorkingFolder.At(@"C:\repos\Northwind.Orders"));
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("worktree"));
    }

    [Fact]
    public async Task RecordTheWorktreeBeforeCopyingIncludes()
    {
        int recordedWhenCopying = -1;
        FakeWorktreeIncludeCopier copier = new FakeWorktreeIncludeCopier().WhenCopying(() => recordedWhenCopying = store.ReadCreatedWorktreesAsync().Result.Count);

        await ServiceWith(copier).LaunchAsync(NewWorktree, CancellationToken.None);

        copier.Calls.ShouldHaveSingleItem();
        recordedWhenCopying.ShouldBe(1);
    }

    [Fact]
    public async Task ReportAFailedIncludeCopyAndKeepTheWorktreeRecorded()
    {
        FakeWorktreeIncludeCopier copier = new FakeWorktreeIncludeCopier().Throwing(new IOException("The process cannot access the file"));

        LaunchOutcome outcome = await ServiceWith(copier).LaunchAsync(NewWorktree, CancellationToken.None);

        outcome.ShouldBeOfType<LaunchOutcome.Failed>().Message.ShouldContain("The process cannot access the file");
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("--bg"));
        (await store.ReadCreatedWorktreesAsync()).Single().Path.ShouldBe(FlakyTests.Path);
    }

    [Theory]
    [MemberData(nameof(GitFailures))]
    public async Task ReportAWorktreeAddThatRanOutOfTimeAsAFailure(Exception failure, string message)
    {
        processes.Throw(request => request.FileName == "git" && request.Arguments.Contains("worktree"), failure);

        LaunchOutcome outcome = await ServiceWith(new FakeWorktreeIncludeCopier()).LaunchAsync(NewWorktree, CancellationToken.None);

        outcome.ShouldBe(new LaunchOutcome.Failed(message));
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("--bg"));
    }

    public static TheoryData<Exception, string> GitFailures => new()
    {
        { new ProcessTimedOutException("git", TimeSpan.FromMinutes(1)), "git did not finish within 60 seconds and was ended" },
        { new System.ComponentModel.Win32Exception(2, "The system cannot find the file specified"), "The system cannot find the file specified" },
    };

    [Fact]
    public async Task ReportAFailedRecordAsAFailure()
    {
        store.FailNextCreatedWorktreeRecord(new UnauthorizedAccessException("Access to the path is denied"));

        LaunchOutcome outcome = await ServiceWith(new FakeWorktreeIncludeCopier()).LaunchAsync(NewWorktree, CancellationToken.None);

        outcome.ShouldBeOfType<LaunchOutcome.Failed>().Message.ShouldContain("Access to the path is denied");
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("--bg"));
    }

    [Fact]
    public async Task CreateTheWorktreeUnderTheWorktreeRootFromTheRemoteDefaultBeforeStarting()
    {
        await Service.LaunchAsync(NewWorktree, CancellationToken.None);

        ProcessRequest add = processes.CapturedRequests.Single(request => request.Arguments.Contains("add"));
        add.WorkingDirectory.ShouldBe(new WorkingFolder.At(@"C:\repos\Northwind.Orders"));
        add.Arguments.ShouldBe(["worktree", "add", @"C:\Users\me\source\worktrees\Northwind.Orders-fix-flaky-tests", "-b", "fix-flaky-tests", "origin/main"]);
        processes.CapturedRequests.Single(request => request.Arguments.Contains("--bg")).WorkingDirectory.ShouldBe(new WorkingFolder.At(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-flaky-tests"));
        (await store.ReadCreatedWorktreesAsync()).Single().Branch.ShouldBe(BranchName.From("fix-flaky-tests"));
    }

    [Fact]
    public async Task RecordAWorktreeCreatedUnderTheWorktreeRoot()
    {
        await Service.LaunchAsync(NewWorktree, CancellationToken.None);

        CreatedWorktree created = (await store.ReadCreatedWorktreesAsync()).Single();
        created.Path.ShouldBe(FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-flaky-tests"));
        created.Repository.ShouldBe(Repository.Path);
    }

    [Fact]
    public async Task BranchFromHeadWhenAskedOrWhenThereIsNoRemoteDefault()
    {
        await Service.LaunchAsync(NewWorktree with { Base = WorktreeBase.Head }, CancellationToken.None);
        processes.CapturedRequests.Single(request => request.Arguments.Contains("add")).Arguments[^1].ShouldBe("HEAD");

        processes.Answer(request => request.Arguments.Contains("symbolic-ref"), new ProcessResult(128, string.Empty, "fatal: not a symbolic ref"));
        await Service.LaunchAsync(NewWorktree, CancellationToken.None);
        processes.CapturedRequests.Last(request => request.Arguments.Contains("add")).Arguments[^1].ShouldBe("HEAD");
    }

    [Fact]
    public async Task FetchTheBaseBeforeAddingTheWorktreeAndBranchFromIt()
    {
        LaunchOutcome outcome = await Service.LaunchAsync(NewWorktree, CancellationToken.None);

        IReadOnlyList<ProcessRequest> requests = processes.CapturedRequests;
        int fetch = Index(requests, IsFetchFromOrigin);
        int add = Index(requests, request => request.Arguments.Contains("add"));
        fetch.ShouldBeGreaterThanOrEqualTo(0);
        fetch.ShouldBeLessThan(add);
        requests[fetch].Arguments.ShouldBe(["fetch", "origin", "+refs/heads/main:refs/remotes/origin/main"]);
        requests[fetch].WorkingDirectory.ShouldBe(new WorkingFolder.At(@"C:\repos\Northwind.Orders"));
        requests[add].Arguments[^1].ShouldBe("origin/main");
        outcome.ShouldBeAssignableTo<LaunchOutcome.Started>().ShouldNotBeNull().Update.ShouldBe(new BaseUpdate.Current());
    }

    [Fact]
    public async Task FetchNothingWhenBeforeBranchingIsNothing()
    {
        await Service.LaunchAsync(NewWorktree with { BeforeBranching = BeforeBranching.None }, CancellationToken.None);

        processes.CapturedRequests.ShouldNotContain(request => IsFetchFromOrigin(request));
        processes.CapturedRequests.Single(request => request.Arguments.Contains("add")).Arguments[^1].ShouldBe("origin/main");
    }

    [Fact]
    public async Task FetchNothingAndBranchFromHeadWhenOriginHasNoHead()
    {
        processes.Answer(request => request.Arguments.Contains("symbolic-ref"), new ProcessResult(128, string.Empty, "fatal: ref refs/remotes/origin/HEAD is not a symbolic ref"));

        LaunchOutcome outcome = await Service.LaunchAsync(NewWorktree with { BeforeBranching = BeforeBranching.Pull }, CancellationToken.None);

        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("fetch"));
        processes.CapturedRequests.Single(request => request.Arguments.Contains("add")).Arguments[^1].ShouldBe("HEAD");
        outcome.ShouldBeAssignableTo<LaunchOutcome.Started>().ShouldNotBeNull().Update.ShouldBe(new BaseUpdate.Current());
    }

    [Fact]
    public async Task FetchNothingForTheHeadBaseTheCurrentBranchOrAWorktreeThatExists()
    {
        await Service.LaunchAsync(NewWorktree with { Base = WorktreeBase.Head, BeforeBranching = BeforeBranching.Pull }, CancellationToken.None);
        await Service.LaunchAsync(CurrentBranch with { BeforeBranching = BeforeBranching.Pull }, CancellationToken.None);
        await Service.LaunchAsync(NewWorktree with { Place = new LaunchPlace.ExistingWorktree(FlakyTests), BeforeBranching = BeforeBranching.Pull }, CancellationToken.None);

        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("fetch") || request.Arguments.Contains("merge"));
    }

    [Fact]
    public async Task StillCreateTheWorktreeAndStartTheSessionWhenTheFetchFails()
    {
        processes.Answer(IsFetchFromOrigin, new ProcessResult(128, string.Empty, "fatal: unable to access 'https://github.com/northwind/Northwind.Orders.git/': Could not resolve host: github.com"));

        LaunchOutcome outcome = await Service.LaunchAsync(NewWorktree, CancellationToken.None);

        processes.CapturedRequests.Single(request => request.Arguments.Contains("add")).Arguments[^1].ShouldBe("origin/main");
        processes.CapturedRequests.ShouldContain(request => request.Arguments.Contains("--bg"));
        (await store.ReadCreatedWorktreesAsync()).ShouldHaveSingleItem();
        BaseUpdate.NotFetched notFetched = outcome.ShouldBeOfType<LaunchOutcome.Started>().Update.ShouldBeOfType<BaseUpdate.NotFetched>();
        notFetched.Base.ShouldBe(RemoteBranch.From("origin/main"));
        notFetched.Reason.ShouldContain("Could not resolve host: github.com");
    }

    [Fact]
    public async Task SkipCreationWhenReusingAnExistingWorktree()
    {
        await Service.LaunchAsync(NewWorktree with { Place = new LaunchPlace.ExistingWorktree(FlakyTests) }, CancellationToken.None);

        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("add"));
        (await store.ReadCreatedWorktreesAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task RecordTheRepositoryAsRecent()
    {
        await Service.LaunchAsync(CurrentBranch, CancellationToken.None);

        (await store.ReadRecentRepositoriesAsync()).ShouldBe([FolderPath.From(@"C:\repos\Northwind.Orders")]);
    }

    [Fact]
    public async Task AnswerStartedWithoutListing()
    {
        LaunchOutcome outcome = await Service.LaunchAsync(CurrentBranch, CancellationToken.None);

        outcome.ShouldBeOfType<LaunchOutcome.Started>().JobId.ShouldBe(JobId.From("81cdb0f9"));
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("agents"));
    }

    [Fact]
    public async Task CarryOnWhenTheRecentRepositoryCannotBeRecorded()
    {
        GitCli git = new(processes, "git", new FakeTimeProvider(Fixtures.Noon));
        LaunchService service = new(new ClaudeCli(processes, Claude), git, new BaseUpdater(git, new BaseFetches(git, new FakeTimeProvider(Fixtures.Noon))), new RefusesToRecord(), store, store, new WorktreeIncludeCopier(git), new FakeTimeProvider(Fixtures.Noon), progress, log);

        LaunchOutcome outcome = await service.LaunchAsync(CurrentBranch, CancellationToken.None);

        outcome.ShouldBeOfType<LaunchOutcome.Started>();
        Failed recorded = log.Snapshot().Select(timed => timed.Event).ShouldHaveSingleItem().ShouldBeOfType<Failed>();
        recorded.Site.ShouldBe(FailureSite.Effect);
        recorded.What.ShouldNotBeNull().ToString().ShouldBe(CodeName.For(typeof(LaunchService)).ToString());
        recorded.Failure.ToString().ShouldNotContain("the state folder refused");
    }

    [Fact]
    public async Task KeepTheDescriptionUnderTheStartedJob()
    {
        SessionDescription description = SessionDescription.From("Chase the flaky stock import");

        await Service.LaunchAsync(CurrentBranch with { Description = new OptionalDescription.Given(description) }, CancellationToken.None);

        (await store.ReadDescriptionsAsync()).ShouldBe([new DescribedSession(JobId.From("81cdb0f9"), description, Fixtures.Noon)]);
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Any(argument => argument.Contains("stock import", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task KeepNoDescriptionWhenNoneWasGiven()
    {
        await Service.LaunchAsync(CurrentBranch, CancellationToken.None);

        (await store.ReadDescriptionsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task CarryOnWhenTheDescriptionCannotBeKept()
    {
        store.FailNextDescriptionWrite(new IOException("refused: Chase the flaky stock import"));

        LaunchOutcome outcome = await Service.LaunchAsync(CurrentBranch with { Description = new OptionalDescription.Given(SessionDescription.From("Chase the flaky stock import")) }, CancellationToken.None);

        outcome.ShouldBeOfType<LaunchOutcome.Started>();
        log.Snapshot().Select(timed => timed.Event).ShouldHaveSingleItem().ShouldBeOfType<Failed>().Failure.ToString().ShouldNotContain("stock import");
    }

    /// <summary>A state folder that refuses the write.</summary>
    private sealed class RefusesToRecord : IRecentRepositories
    {
        public Task<IReadOnlyList<FolderPath>> ReadRecentRepositoriesAsync() => Task.FromResult<IReadOnlyList<FolderPath>>([]);

        public Task RecordRecentRepositoryAsync(FolderPath repository) => throw new IOException("the state folder refused");
    }

    [Fact]
    public async Task ReportAnUntrustedWorkspaceWithoutThrowing()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Workspace not trusted. Run `claude` in C:\\repos\\Northwind.Orders once and accept the trust prompt, then retry."));

        LaunchOutcome outcome = await Service.LaunchAsync(CurrentBranch, CancellationToken.None);

        outcome.ShouldBeOfType<LaunchOutcome.WorkspaceNotTrusted>();
    }

    [Fact]
    public async Task ReportAStartTheCliRefusedAsAFailureWithItsMessage()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Couldn't start the background service"));

        LaunchOutcome outcome = await Service.LaunchAsync(CurrentBranch, CancellationToken.None);

        outcome.ShouldBe(new LaunchOutcome.Failed("Couldn't start the background service"));
    }

    [Fact]
    public async Task RecordNoRecentRepositoryWhenTheStartFails()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Couldn't start the background service"));

        await Service.LaunchAsync(CurrentBranch, CancellationToken.None);

        (await store.ReadRecentRepositoriesAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task KeepTheNewWorktreeRecordedWhenTheStartFails()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Couldn't start the background service"));

        LaunchOutcome outcome = await Service.LaunchAsync(NewWorktree, CancellationToken.None);

        outcome.ShouldBe(new LaunchOutcome.Failed("Couldn't start the background service"));
        (await store.ReadCreatedWorktreesAsync()).ShouldHaveSingleItem().Repository.ShouldBe(FolderPath.From(@"C:\repos\Northwind.Orders"));
    }

    [Fact]
    public async Task CarryAPullThatWasNotFastForwardedOnTheStart()
    {
        processes
            .Answer(request => request.Arguments is ["worktree", "list", ..], new ProcessResult(0, "worktree C:/repos/Northwind.Orders\nHEAD 0f3c2a1\nbranch refs/heads/main\n\n", string.Empty))
            .Answer(request => request.Arguments.Contains("merge"), new ProcessResult(1, string.Empty, "fatal: Not possible to fast-forward, aborting.\n"));

        LaunchOutcome outcome = await Service.LaunchAsync(NewWorktree with { BeforeBranching = BeforeBranching.Pull }, CancellationToken.None);

        BaseUpdate.NotFastForwarded refused = outcome.ShouldBeOfType<LaunchOutcome.Started>().Update.ShouldBeOfType<BaseUpdate.NotFastForwarded>();
        refused.Branch.ShouldBe(BranchName.From("main"));
        refused.Refusal.ShouldBeOfType<FastForwardRefusal.Refused>().Reason.ShouldContain("Not possible to fast-forward");
    }

    private static bool IsFetchFromOrigin(ProcessRequest request) => request.Arguments is ["fetch", "origin", ..];

    private static int Index(IReadOnlyList<ProcessRequest> requests, Func<ProcessRequest, bool> matches) => requests.Select((request, index) => matches(request) ? index : -1).FirstOrDefault(index => index >= 0, -1);

    [Fact]
    public async Task ReportAGitRefusalAsAFailureWithItsMessage()
    {
        processes.Answer(request => request.Arguments.Contains("add"), new ProcessResult(128, string.Empty, "fatal: 'fix-flaky-tests' is already checked out"));

        LaunchOutcome outcome = await Service.LaunchAsync(NewWorktree, CancellationToken.None);

        outcome.ShouldBeOfType<LaunchOutcome.Failed>().Message.ShouldContain("already checked out");
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("--bg"));
    }

    public static TheoryData<LaunchPlan, LaunchSteps, LaunchStage[]> PlansAndTheirSteps => new()
    {
        { NewWorktree, LaunchSteps.ForNewWorktree(NewWorktree.Name, RemoteBranch.From("origin/main"), BeforeBranching.Fetch), [LaunchStage.Fetching, LaunchStage.CreatingWorktree, LaunchStage.StartingClaude] },
        { NewWorktree with { BeforeBranching = BeforeBranching.Pull }, LaunchSteps.ForNewWorktree(NewWorktree.Name, RemoteBranch.From("origin/main"), BeforeBranching.Pull), [LaunchStage.Pulling, LaunchStage.CreatingWorktree, LaunchStage.StartingClaude] },
        { NewWorktree with { BeforeBranching = BeforeBranching.None }, LaunchSteps.ForNewWorktree(NewWorktree.Name, RemoteBranch.From("origin/main"), BeforeBranching.None), [LaunchStage.CreatingWorktree, LaunchStage.StartingClaude] },
        { CurrentBranch, LaunchSteps.WithoutANewWorktree(CurrentBranch.Name), [LaunchStage.StartingClaude] },
    };

    [Theory]
    [MemberData(nameof(PlansAndTheirSteps))]
    public async Task ReportEachStepItRuns(LaunchPlan plan, LaunchSteps steps, LaunchStage[] stages)
    {
        IReadOnlyList<LaunchStep> reported = await ReportedAsync(plan);

        reported.ShouldBe(Steps(steps, stages));
    }

    [Fact]
    public async Task ReportEachStepAsItBegins()
    {
        List<(LaunchStage Stage, int RunsBefore)> heard = [];
        progress.OnStep = step => heard.Add((step.Stage, processes.CapturedRequests.Count));

        await Service.LaunchAsync(NewWorktree, CancellationToken.None);

        IReadOnlyList<ProcessRequest> requests = processes.CapturedRequests;
        heard.Single(step => step.Stage == LaunchStage.Fetching).RunsBefore.ShouldBe(Index(requests, IsFetchFromOrigin));
        heard.Single(step => step.Stage == LaunchStage.CreatingWorktree).RunsBefore.ShouldBe(Index(requests, request => request.Arguments.Contains("add")));
        heard.Single(step => step.Stage == LaunchStage.StartingClaude).RunsBefore.ShouldBe(Index(requests, request => request.Arguments.Contains("--bg")));
    }

    [Fact]
    public async Task CarryItsStepsOnTheStartedOutcome()
    {
        LaunchOutcome outcome = await Service.LaunchAsync(NewWorktree with { BeforeBranching = BeforeBranching.Pull }, CancellationToken.None);

        outcome.ShouldBeOfType<LaunchOutcome.Started>().Steps.Step(LaunchStage.OpeningTab).ShouldBe(new LaunchStep(NewWorktree.Name, LaunchStage.OpeningTab, 4, 4, new LaunchBase.Remote(RemoteBranch.From("origin/main"))));
    }

    [Fact]
    public async Task ReportNoFetchStepWithoutOriginHead()
    {
        processes.Answer(request => request.Arguments.Contains("symbolic-ref"), new ProcessResult(128, string.Empty, "fatal: ref refs/remotes/origin/HEAD is not a symbolic ref"));

        IReadOnlyList<LaunchStep> reported = await ReportedAsync(NewWorktree);

        reported.ShouldBe(Steps(LaunchSteps.ForNewWorktree(NewWorktree.Name), LaunchStage.CreatingWorktree, LaunchStage.StartingClaude));
    }

    [Fact]
    public async Task ReportNothingAfterAFailedStart()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Couldn't start the background service"));

        IReadOnlyList<LaunchStep> reported = await ReportedAsync(CurrentBranch);

        reported.ShouldBe(Steps(LaunchSteps.WithoutANewWorktree(CurrentBranch.Name), LaunchStage.StartingClaude));
    }

    [Fact]
    public async Task ReportNothingAfterAWorktreeGitRefused()
    {
        processes.Answer(request => request.Arguments.Contains("add"), new ProcessResult(128, string.Empty, "fatal: 'fix-flaky-tests' is already checked out"));

        IReadOnlyList<LaunchStep> reported = await ReportedAsync(NewWorktree);

        reported.Select(step => step.Stage).ShouldBe([LaunchStage.Fetching, LaunchStage.CreatingWorktree]);
    }

    private async Task<IReadOnlyList<LaunchStep>> ReportedAsync(LaunchPlan plan)
    {
        List<LaunchStep> reported = [];
        progress.OnStep = reported.Add;

        await Service.LaunchAsync(plan, CancellationToken.None);

        return reported;
    }

    private static IReadOnlyList<LaunchStep> Steps(LaunchSteps steps, params LaunchStage[] stages) => [.. stages.Select(steps.Step)];
}