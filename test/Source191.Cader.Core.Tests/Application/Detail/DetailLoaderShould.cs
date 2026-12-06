using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Detail;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Detail;

public sealed class DetailLoaderShould
{
    private static readonly FolderPath Worktree = FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Billing-invoice-pdf");
    private static readonly FolderPath Repository = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing");

    private readonly FakeProcessRunner processes = new FakeProcessRunner()
        .AnswerAll(new ProcessResult(0, string.Empty, string.Empty));

    private readonly InMemoryState state = new();
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);

    private readonly DiagnosticLog log;

    public DetailLoaderShould()
    {
        log = new DiagnosticLog(clock, []);
    }

    private DetailLoader Loader(SessionActivity? activity = null) => new(new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), state, activity ?? new SessionActivity(clock), log);

    [Fact]
    public async Task FillASessionsDetail()
    {
        processes
            .Answer(request => request.Arguments.Contains("status"), new ProcessResult(0, " M a.cs\n M b.cs\n?? c.cs\n", string.Empty))
            .Answer(request => request.Arguments.Contains("rev-list"), new ProcessResult(0, "0\n", string.Empty))
            .Answer(request => request.Arguments.Contains("log"), new ProcessResult(0, "2026-10-30T11:00:00+00:00\n", string.Empty));
        SessionRow row = Row(process: new JobProcess.Running(4242));

        SessionDetail detail = await Loader().SessionAsync(row, CancellationToken.None);

        detail.Row.ShouldBe(row);
        detail.Counts.ShouldBe(new DetailFact<WorktreeCounts>.Known(new WorktreeCounts(3, 0, new LastCommit.Made(new DateTimeOffset(2026, 10, 30, 11, 0, 0, TimeSpan.Zero)))));
        detail.LastPromptedAt.ShouldBe(new LastPrompt.NotSeen());
    }

    [Fact]
    public async Task CarryTheTimeTheSessionWasLastPrompted()
    {
        SessionActivity activity = new(clock);
        SessionRow waiting = Row(process: new JobProcess.Running(4242)) with { Session = Row(process: new JobProcess.Running(4242)).Session with { State = DisplayState.NeedsInput } };
        SessionRow working = waiting with { Session = waiting.Session with { State = DisplayState.Working } };
        clock.Advance(TimeSpan.FromMinutes(3));
        activity.Observe([waiting], [working]);

        SessionDetail detail = await Loader(activity).SessionAsync(working, CancellationToken.None);

        detail.LastPromptedAt.ShouldBe(new LastPrompt.Seen(Fixtures.Noon.AddMinutes(3)));
    }

    [Fact]
    public async Task MarkFailedGitUnavailableAndKeepTheRest()
    {
        processes
            .Answer(request => request.Arguments.Contains("status"), new ProcessResult(128, string.Empty, "fatal: not a git repository"));
        SessionRow row = Row(process: new JobProcess.Running(4242));
        SessionActivity activity = new(clock);
        activity.Observe([row with { Session = row.Session with { State = DisplayState.NeedsInput } }], [row with { Session = row.Session with { State = DisplayState.Working } }]);

        SessionDetail detail = await Loader(activity).SessionAsync(row, CancellationToken.None);

        detail.Counts.ShouldBeOfType<DetailFact<WorktreeCounts>.Unavailable>();
        detail.LastPromptedAt.ShouldBe(new LastPrompt.Seen(clock.GetUtcNow()));
    }

    [Fact]
    public async Task RecordAFailedReadOnceAndAnswerUnavailable()
    {
        processes.Answer(request => request.Arguments.Contains("status"), new ProcessResult(128, string.Empty, "fatal: not a git repository"));
        SessionRow row = Row(process: new JobProcess.Running(4242));
        DetailLoader loader = Loader();

        SessionDetail first = await loader.SessionAsync(row, CancellationToken.None);
        SessionDetail second = await loader.SessionAsync(row, CancellationToken.None);

        first.Counts.ShouldBeOfType<DetailFact<WorktreeCounts>.Unavailable>();
        second.Counts.ShouldBeOfType<DetailFact<WorktreeCounts>.Unavailable>();
        Failed failed = log.Snapshot().Single().Event.ShouldBeOfType<Failed>();
        failed.Site.ShouldBe(FailureSite.Load);
        failed.What.ShouldBe(CodeName.For(typeof(DetailLoader)));
    }

    [Fact]
    public async Task LeaveOutGitCountsForAFolderOutsideARepository()
    {
        SessionRow outside = Row(process: new JobProcess.None()) with { Location = new SessionLocation.Outside("Northwind.Billing") };

        SessionDetail detail = await Loader().SessionAsync(outside, CancellationToken.None);

        detail.Counts.ShouldBeOfType<DetailFact<WorktreeCounts>.NotApplicable>();
    }

    [Fact]
    public async Task RecordAFailedReadWithoutItsFolderOrGitsWords()
    {
        processes.Answer(request => request.Arguments.Contains("status"), new ProcessResult(128, string.Empty, "fatal: not a git repository"));

        await Loader().SessionAsync(Row(process: new JobProcess.Running(4242)), CancellationToken.None);

        string line = DiagnosticLine.Render(log.Snapshot().Single());
        line.ShouldNotContain("Northwind");
        line.ShouldNotContain(@"C:\Users\me");
        line.ShouldNotContain("not a git repository");
    }

    [Fact]
    public async Task LetACancelledReadThroughUnrecorded()
    {
        processes.Throw(request => request.Arguments.Contains("status"), new OperationCanceledException());

        await Should.ThrowAsync<OperationCanceledException>(() => Loader().SessionAsync(Row(process: new JobProcess.Running(4242)), CancellationToken.None));

        log.Snapshot().ShouldBeEmpty();
    }

    [Fact]
    public async Task AskGitNothingForASessionWhoseFolderHasGone()
    {
        SessionRow gone = Row(process: new JobProcess.None()) with { Location = new SessionLocation.FolderGone("Northwind.Billing-invoice-pdf") };

        SessionDetail detail = await Loader().SessionAsync(gone, CancellationToken.None);

        detail.Counts.ShouldBeOfType<DetailFact<WorktreeCounts>.NotApplicable>();
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task FillAWorktreesDetailWithItsUnpushedCommits()
    {
        await state.RecordCreatedWorktreeAsync(new CreatedWorktree(Worktree, BranchName.From("invoice-pdf"), Repository, new DateTimeOffset(2026, 10, 23, 9, 14, 0, TimeSpan.Zero)));
        processes
            .Answer(request => request.Arguments.Contains("symbolic-ref"), new ProcessResult(0, "origin/main\n", string.Empty))
            .Answer(request => request.Arguments.Contains("merge-base"), new ProcessResult(1, string.Empty, string.Empty))
            .Answer(request => request.Arguments.Contains("log"), new ProcessResult(0, "a1b2c3d\t2026-10-30T10:00:00+00:00\tSplit the invoice totals\n", string.Empty));

        WorktreeDetail detail = await Loader().WorktreeAsync(WorktreeRowOf(unpushed: 12, dirty: 0), listRows: 4, CancellationToken.None);

        detail.Created.ShouldBeOfType<WorktreeOrigin.CreatedHere>().Record.CreatedAt.ShouldBe(new DateTimeOffset(2026, 10, 23, 9, 14, 0, TimeSpan.Zero));
        detail.Merge.ShouldBe(new DetailFact<MergeState>.Known(new MergeState("origin/main", Merged: false)));
        detail.Commits.ShouldBeOfType<DetailFact<IReadOnlyList<UnpushedCommit>>.Known>().Value.Single().Subject.ShouldBe("Split the invoice totals");
        detail.ChangedFiles.ShouldBeOfType<DetailFact<IReadOnlyList<string>>.NotApplicable>();
        processes.CapturedRequests.ShouldContain(request => request.Arguments.Contains("-n") && request.Arguments.Contains("4"));
    }

    [Fact]
    public async Task ReadAWorktreesIndependentFactsTogether()
    {
        TaskCompletionSource origin = new(TaskCreationOptions.RunContinuationsAsynchronously);
        state.HoldNextCreatedWorktreesRead(origin.Task);
        HeldRuns runs = new(_ => true);
        runs.Attach(processes);

        Task<WorktreeDetail> reading = Loader().WorktreeAsync(WorktreeRowOf(unpushed: 12, dirty: 0), listRows: 4, CancellationToken.None);

        // The origin record and both git reads are held, so the merge check and the commits can only both start if nothing waits for another.
        await runs.WhenStarted(request => request.Arguments.Contains("symbolic-ref") || request.Arguments.Contains("log"), 2).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        origin.SetResult();
        runs.OpenAll();
        WorktreeDetail detail = await reading;

        detail.Merge.ShouldBeOfType<DetailFact<MergeState>.Known>();
        detail.Commits.ShouldBeOfType<DetailFact<IReadOnlyList<UnpushedCommit>>.Known>();
        runs.MostAtOnce.ShouldBe(2);
    }

    [Fact]
    public async Task KeepAFailedFactUnavailableOnItsOwn()
    {
        await state.RecordCreatedWorktreeAsync(new CreatedWorktree(Worktree, BranchName.From("invoice-pdf"), Repository, new DateTimeOffset(2026, 10, 23, 9, 14, 0, TimeSpan.Zero)));
        processes
            .Throw(request => request.Arguments.Contains("merge-base"), new InvalidOperationException("git could not be started"))
            .Answer(request => request.Arguments.Contains("log"), new ProcessResult(0, "a1b2c3d\t2026-10-30T10:00:00+00:00\tSplit the invoice totals\n", string.Empty));

        WorktreeDetail detail = await Loader().WorktreeAsync(WorktreeRowOf(unpushed: 1, dirty: 0), listRows: 4, CancellationToken.None);

        detail.Merge.ShouldBeOfType<DetailFact<MergeState>.Unavailable>();
        detail.Created.ShouldBeOfType<WorktreeOrigin.CreatedHere>();
        detail.Commits.ShouldBeOfType<DetailFact<IReadOnlyList<UnpushedCommit>>.Known>().Value.Single().Subject.ShouldBe("Split the invoice totals");
    }

    [Fact]
    public async Task ListTheChangedFilesWhenNothingIsUnpushed()
    {
        processes.Answer(request => request.Arguments.Contains("status"), new ProcessResult(0, " M Invoice.cs\n?? Totals.cs\n", string.Empty));

        WorktreeDetail detail = await Loader().WorktreeAsync(WorktreeRowOf(unpushed: 0, dirty: 2), listRows: 4, CancellationToken.None);

        detail.Created.ShouldBe(new WorktreeOrigin.NotCreatedHere());
        detail.ChangedFiles.ShouldBe(new DetailFact<IReadOnlyList<string>>.Known(["Invoice.cs", "Totals.cs"]), new ListOfStringsComparer());
        detail.Commits.ShouldBeOfType<DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable>();
    }

    [Fact]
    public async Task MarkTheGitLinesOfALeftoverUnavailable()
    {
        WorktreeRow leftover = WorktreeRowOf(unpushed: 0, dirty: 0) with { FolderExists = false, OwnerExists = false, Head = new Head.Unknown() };

        WorktreeDetail detail = await Loader().WorktreeAsync(leftover, listRows: 4, CancellationToken.None);

        detail.Merge.ShouldBeOfType<DetailFact<MergeState>.NotApplicable>();
        detail.Commits.ShouldBeOfType<DetailFact<IReadOnlyList<UnpushedCommit>>.Unavailable>();
        detail.ChangedFiles.ShouldBeOfType<DetailFact<IReadOnlyList<string>>.Unavailable>();
    }

    public static TheoryData<WorktreeHealth> RowsWithNoFolderOfTheirOwn => [WorktreeHealth.CheckedOutNowhere, WorktreeHealth.OnlyOnOrigin];

    [Theory]
    [MemberData(nameof(RowsWithNoFolderOfTheirOwn))]
    public async Task ReadNoGitForARowWithNoFolderOfItsOwn(WorktreeHealth health)
    {
        WorktreeRow row = WorktreeRowOf(unpushed: 2, dirty: 0) with { Path = Repository, Health = health };

        WorktreeDetail detail = await Loader().WorktreeAsync(row, listRows: 4, CancellationToken.None);

        detail.Merge.ShouldBeOfType<DetailFact<MergeState>.NotApplicable>();
        detail.Commits.ShouldBeOfType<DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable>();
        detail.ChangedFiles.ShouldBeOfType<DetailFact<IReadOnlyList<string>>.NotApplicable>();
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task AskForNoMergeStateOfAWorktreeOnADetachedHead()
    {
        WorktreeRow detached = WorktreeRowOf(unpushed: 0, dirty: 0) with { Head = new Head.Detached() };

        WorktreeDetail detail = await Loader().WorktreeAsync(detached, listRows: 4, CancellationToken.None);

        detail.Merge.ShouldBeOfType<DetailFact<MergeState>.NotApplicable>();
    }

    private static SessionRow Row(JobProcess process)
    {
        Session.Background session = new(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("invoice-pdf"), Worktree, Fixtures.Noon, DisplayState.Working, process);

        return new SessionRow(session, new SessionLocation.InRepository("Northwind.Billing", Repository), new Head.OnBranch(BranchName.From("invoice-pdf")), new LiveTab.None(), HasTranscript: true);
    }

    private static WorktreeRow WorktreeRowOf(int unpushed, int dirty) =>
        new(Repository, Worktree, new Head.OnBranch(BranchName.From("invoice-pdf")), new WorktreeHealth(WorktreeHealthKind.Ok, new HealthReason.None()), dirty, unpushed, new LastCommit.Made(Fixtures.Noon), new WorktreeSession.None(), LeftoverFileCount: 0, OwnerExists: true, FolderExists: true);

    /// <summary>Records compare lists by reference, so a known list is compared by its items.</summary>
    private sealed class ListOfStringsComparer : IEqualityComparer<DetailFact<IReadOnlyList<string>>>
    {
        public bool Equals(DetailFact<IReadOnlyList<string>>? x, DetailFact<IReadOnlyList<string>>? y) =>
            x is DetailFact<IReadOnlyList<string>>.Known known && y is DetailFact<IReadOnlyList<string>>.Known other && known.Value.SequenceEqual(other.Value);

        public int GetHashCode(DetailFact<IReadOnlyList<string>> obj) => 0;
    }

    [Fact]
    public async Task ReadNoChangedFilesWhenNothingHasChanged()
    {
        WorktreeDetail detail = await Loader().WorktreeAsync(WorktreeRowOf(unpushed: 0, dirty: 0), listRows: 4, CancellationToken.None);

        detail.ChangedFiles.ShouldBeOfType<DetailFact<IReadOnlyList<string>>.NotApplicable>();
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("status"));
    }

    [Fact]
    public async Task ListTheUnpushedCommitsAloneWhenThereAreChangedFilesToo()
    {
        WorktreeDetail detail = await Loader().WorktreeAsync(WorktreeRowOf(unpushed: 2, dirty: 3), listRows: 4, CancellationToken.None);

        detail.Commits.ShouldBeOfType<DetailFact<IReadOnlyList<UnpushedCommit>>.Known>();
        detail.ChangedFiles.ShouldBeOfType<DetailFact<IReadOnlyList<string>>.NotApplicable>();
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("status"));
    }

    [Fact]
    public async Task RecordNoFailureForAWorktreeNobodyCreatedHere()
    {
        WorktreeDetail detail = await Loader().WorktreeAsync(WorktreeRowOf(unpushed: 0, dirty: 0), listRows: 4, CancellationToken.None);

        detail.Created.ShouldBe(new WorktreeOrigin.NotCreatedHere());
        log.Snapshot().ShouldBeEmpty();
    }
}