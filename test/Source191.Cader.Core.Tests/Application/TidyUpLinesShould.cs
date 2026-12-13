using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class TidyUpLinesShould
{
    private const string Repository = @"C:\Users\me\source\repos\Northwind.Orders";
    private const string Worktree = @"C:\Users\me\source\worktrees\Northwind.Orders-fix-123";
    private const string GoneFolder = @"C:\Users\me\source\worktrees\Northwind.Orders-old-spike";

    private static readonly DateTimeOffset Now = Fixtures.Noon;

    private readonly FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
    private readonly FakeFolders folders = new FakeFolders().WithDirectory(Repository).WithDirectory(Worktree);

    private readonly LatestWorktrees latest = new();
    private readonly LatestSessions sessions = new(new ClaudeCli(new FakeProcessRunner().Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, "[]", string.Empty)), @"C:\Users\me\.local\bin\claude.exe"));

    private TidyUpLines Lines => new(new GitCli(processes, "git", new FakeTimeProvider(Now)), folders, new FakeTimeProvider(Now), latest, sessions);

    [Fact]
    public async Task SayNothingIsScannedBeforeTheFirstScan()
    {
        TidyUpBuild build = await Lines.BuildAsync(CancellationToken.None);

        build.ShouldBe(new TidyUpBuild.NotScannedYet());
    }

    [Fact]
    public async Task SayThereIsNothingToTidyWhenNothingLooksFinished()
    {
        latest.Publish([Row(WorktreeHealthKind.Ok) with { Flag = BranchFlagKind.NoPullRequest }]);
        await sessions.ListAsync(CancellationToken.None);

        TidyUpBuild build = await Lines.BuildAsync(CancellationToken.None);

        build.ShouldBe(new TidyUpBuild.NothingToTidy());
    }

    [Fact]
    public async Task BuildTheLinesFromTheLatestScan()
    {
        latest.Publish([Row(WorktreeHealthKind.Branch, Repository) with { Flag = BranchFlagKind.Gone }]);
        await sessions.ListAsync(CancellationToken.None);

        TidyUpBuild build = await Lines.BuildAsync(CancellationToken.None);

        build.ShouldBeOfType<TidyUpBuild.Lines>().All.Select(line => line is TidyLine.Item item ? item.Name : "heading").ShouldBe(["heading", "fix-123"]);
    }

    public static TheoryData<WorktreeHealthKind, BranchFlagKind, PullRequestState?, TidyGroup?> Listings => new()
    {
        { WorktreeHealthKind.Ok, BranchFlagKind.Gone, null, TidyGroup.Worktrees },
        { WorktreeHealthKind.Ok, BranchFlagKind.Closed, PullRequestState.Closed, TidyGroup.Worktrees },
        { WorktreeHealthKind.Ok, BranchFlagKind.LeftBehind, PullRequestState.Merged, TidyGroup.Worktrees },
        { WorktreeHealthKind.Ok, BranchFlagKind.None, PullRequestState.Merged, TidyGroup.Worktrees },
        { WorktreeHealthKind.Ok, BranchFlagKind.None, PullRequestState.Completed, TidyGroup.Worktrees },
        { WorktreeHealthKind.Locked, BranchFlagKind.Gone, null, TidyGroup.Worktrees },
        { WorktreeHealthKind.Branch, BranchFlagKind.Gone, null, TidyGroup.Branches },
        { WorktreeHealthKind.Orphan, BranchFlagKind.None, null, TidyGroup.LeftoverFolders },
        { WorktreeHealthKind.Broken, BranchFlagKind.None, null, TidyGroup.LeftoverFolders },
        { WorktreeHealthKind.Empty, BranchFlagKind.None, null, TidyGroup.LeftoverFolders },
        { WorktreeHealthKind.Ok, BranchFlagKind.None, PullRequestState.Open, null },
        { WorktreeHealthKind.Ok, BranchFlagKind.NoPullRequest, null, null },
        { WorktreeHealthKind.Branch, BranchFlagKind.NoPullRequest, null, null },
        { WorktreeHealthKind.Origin, BranchFlagKind.Gone, null, null },
        { WorktreeHealthKind.Elsewhere, BranchFlagKind.Gone, null, null },
    };

    [Theory]
    [MemberData(nameof(Listings))]
    public async Task ListOnlyWhatLooksFinished(WorktreeHealthKind health, BranchFlagKind flag, PullRequestState? state, TidyGroup? group)
    {
        WorktreeRow row = Row(health) with { Flag = flag, PullRequest = state is PullRequestState known ? Found(known) : new PullRequestLookup.Missing(PullRequestGap.NoPullRequest, new LookupHost.NotRead()) };

        IReadOnlyList<TidyLine.Item> items = Items(await Lines.LinesAsync([row], [], CancellationToken.None));

        items.Select(item => (TidyGroup?)item.Group).ShouldBe(group is TidyGroup listed ? [listed] : []);
    }

    [Fact]
    public async Task ListAStoppedSessionWhoseFolderHasGone()
    {
        Session.Background stale = Stopped(GoneFolder);

        IReadOnlyList<TidyLine> lines = await Lines.LinesAsync([], [stale], CancellationToken.None);

        lines.ShouldBe([new TidyLine.Heading(TidyGroup.Sessions), new TidyLine.Item($"session|{stale.JobId.Value}", TidyGroup.Sessions, "old-spike", new TidyVerdict.Ready(), new TidyTarget.StaleSession(stale))]);
    }

    [Fact]
    public async Task LeaveOutASessionWhoseFolderIsThereOrThatIsRunning()
    {
        Session.Background running = Stopped(GoneFolder) with { Process = new JobProcess.Running(4242) };

        IReadOnlyList<TidyLine> lines = await Lines.LinesAsync([], [Stopped(Worktree), running], CancellationToken.None);

        lines.ShouldBeEmpty();
    }

    [Fact]
    public async Task FindNothingAtRiskInASquashMergedWorktreeWhoseCommitsAreAllInsideTheMergedHead()
    {
        WorktreeRow squashed = Merged(Row(WorktreeHealthKind.Ok) with { UnpushedCommits = 3 }, commitsAfter: 0);

        TidyLine.Item item = Items(await Lines.LinesAsync([squashed], [], CancellationToken.None)).ShouldHaveSingleItem();

        item.Verdict.ShouldBe(new TidyVerdict.Ready());
    }

    [Fact]
    public async Task CountCommitsOnNoRemoteAsAtRiskWhenTheMergedHeadLacksOne()
    {
        WorktreeRow behind = Merged(Row(WorktreeHealthKind.Ok) with { UnpushedCommits = 1, Flag = BranchFlagKind.LeftBehind }, commitsAfter: 1);

        TidyLine.Item item = Items(await Lines.LinesAsync([behind], [], CancellationToken.None)).ShouldHaveSingleItem();

        item.Verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.CommitsAtRisk(1)));
    }

    [Fact]
    public async Task NameAStoppedSessionInTheWorktreeAsAMinorLoss()
    {
        Session.Background stopped = Stopped(Worktree);

        TidyLine.Item item = Items(await Lines.LinesAsync([Merged(Row(WorktreeHealthKind.Ok), commitsAfter: 0)], [stopped], CancellationToken.None)).ShouldHaveSingleItem();

        item.Verdict.ShouldBe(new TidyVerdict.Minor([new MinorLoss.StoppedSessions(new SessionNames([stopped.Name]))]), new VerdictComparer());
        item.Target.ShouldBeOfType<TidyTarget.Worktree>().Stopped.ShouldBe([stopped]);
    }

    [Fact]
    public async Task BlockAWorktreeWithARunningSessionWithoutListingItsIgnoredFiles()
    {
        Session.Interactive running = new(SessionId.From("sess-9"), Listed.As("fix-123"), FolderPath.From(Worktree), Now, DisplayState.Working, 4242);

        TidyLine.Item item = Items(await Lines.LinesAsync([Merged(Row(WorktreeHealthKind.Ok), commitsAfter: 0)], [running], CancellationToken.None)).ShouldHaveSingleItem();

        item.Verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.RunningSession(Listed.As("fix-123"))));
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("ls-files"));
    }

    [Theory]
    [InlineData(".env\0bin/Debug/app.dll\0", 1)]
    [InlineData("bin/Debug/app.dll\0obj/project.assets.json\0", 0)]
    public async Task CountTheWorktreesIgnoredFilesOutsideBuildOutput(string ignored, int outside)
    {
        processes.Answer(request => request.Arguments.Contains("ls-files"), new ProcessResult(0, ignored, string.Empty));

        TidyLine.Item item = Items(await Lines.LinesAsync([Merged(Row(WorktreeHealthKind.Ok), commitsAfter: 0)], [], CancellationToken.None)).ShouldHaveSingleItem();

        item.Verdict.ShouldBe(outside > 0 ? new TidyVerdict.Minor([new MinorLoss.IgnoredFiles(outside)]) : new TidyVerdict.Ready(), new VerdictComparer());
        processes.CapturedRequests.Single(request => request.Arguments.Contains("ls-files")).WorkingDirectory.ShouldBe(new WorkingFolder.At(Worktree));
    }

    [Fact]
    public async Task BlockAWorktreeWhoseIgnoredFilesGitCannotList()
    {
        processes.Answer(request => request.Arguments.Contains("ls-files"), new ProcessResult(128, string.Empty, "fatal: not a git repository\n"));

        TidyLine.Item item = Items(await Lines.LinesAsync([Merged(Row(WorktreeHealthKind.Ok), commitsAfter: 0)], [], CancellationToken.None)).ShouldHaveSingleItem();

        item.Verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.IgnoredFilesNotRead()));
    }

    [Fact]
    public async Task BlockAWorktreeWithChangesWithoutListingItsIgnoredFiles()
    {
        TidyLine.Item item = Items(await Lines.LinesAsync([Merged(Row(WorktreeHealthKind.Ok) with { DirtyFiles = 3 }, commitsAfter: 0)], [], CancellationToken.None)).ShouldHaveSingleItem();

        item.Verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.Changes(3)));
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("ls-files"));
    }

    [Fact]
    public async Task BlockALeftoverHoldingFiles()
    {
        TidyLine.Item item = Items(await Lines.LinesAsync([Row(WorktreeHealthKind.Orphan) with { LeftoverFileCount = 12 }], [], CancellationToken.None)).ShouldHaveSingleItem();

        item.Verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.LeftoverFiles(12, AtLeast: false)));
    }

    [Fact]
    public async Task CountAMergeWithinADayAsFinishedRecently()
    {
        WorktreeRow recent = Merged(Row(WorktreeHealthKind.Branch, Repository), commitsAfter: 0, finished: Now.AddHours(-3));

        TidyLine.Item item = Items(await Lines.LinesAsync([recent], [], CancellationToken.None)).ShouldHaveSingleItem();

        item.Verdict.ShouldBe(new TidyVerdict.Minor([new MinorLoss.FinishedRecently()]), new VerdictComparer());
    }

    [Fact]
    public async Task GroupTheLinesUnderHeadingsInOrderAndNamesAToZ()
    {
        WorktreeRow worktree = Merged(Row(WorktreeHealthKind.Ok), commitsAfter: 0);
        WorktreeRow spike = Row(WorktreeHealthKind.Branch, Repository, "spike") with { Flag = BranchFlagKind.Gone };
        WorktreeRow alpha = Row(WorktreeHealthKind.Branch, Repository, "Alpha") with { Flag = BranchFlagKind.Gone };
        WorktreeRow empty = Row(WorktreeHealthKind.Empty, @"C:\Users\me\source\worktrees\Northwind.Orders-old");
        Session.Background stale = Stopped(GoneFolder);

        IReadOnlyList<TidyLine> lines = await Lines.LinesAsync([spike, empty, worktree, alpha], [stale], CancellationToken.None);

        lines.Select(Describe).ShouldBe(["Worktrees", "Northwind.Orders-fix-123", "Branches", "Alpha", "spike", "LeftoverFolders", "Northwind.Orders-old", "Sessions", "old-spike"]);
    }

    private static string Describe(TidyLine line) => line switch
    {
        TidyLine.Heading heading => heading.Group.ToString(),
        TidyLine.Item item => item.Name,
    };

    private static List<TidyLine.Item> Items(IReadOnlyList<TidyLine> lines) => [.. lines.OfType<TidyLine.Item>()];

    private static Session.Background Stopped(string folder) =>
        new(SessionId.From("sess-1"), JobId.From("81cdb0f9"), Listed.As(folder == GoneFolder ? "old-spike" : "fix-123"), FolderPath.From(folder), Now.AddDays(-2), DisplayState.Stopped, new JobProcess.None());

    private static WorktreeRow Row(WorktreeHealthKind health, string path = Worktree, string branch = "fix-123") =>
        new(FolderPath.From(Repository), FolderPath.From(path), new Head.OnBranch(BranchName.From(branch)), new WorktreeHealth(health, new HealthReason.None()), 0, 0, new LastCommit.Made(Now.AddDays(-3)), new WorktreeSession.None(), 0, OwnerExists: true, FolderExists: true);

    private static WorktreeRow Merged(WorktreeRow row, int commitsAfter, DateTimeOffset? finished = null) =>
        row with { PullRequest = Found(PullRequestState.Merged, finished ?? Now.AddDays(-2)), CommitsAfterMerge = commitsAfter };

    private static PullRequestLookup.Found Found(PullRequestState state) => Found(state, Now.AddDays(-2));

    private static PullRequestLookup.Found Found(PullRequestState state, DateTimeOffset finished) =>
        new(new PullRequest(PullRequestHost.GitHub, 41, new Uri("https://github.com/northwind/orders/pull/41"), state, Now.AddDays(-5), new HeadCommit.Known(CommitId.From("a1b2c3d4e5f60718293a4b5c6d7e8f9012345678")), new RecordedTime.At(finished)));

    /// <summary>A minor verdict holds a list, which a record compares by reference, so its losses are compared in order instead.</summary>
    private sealed class VerdictComparer : IEqualityComparer<TidyVerdict>
    {
        public bool Equals(TidyVerdict? x, TidyVerdict? y) => (x, y) switch
        {
            (TidyVerdict.Minor left, TidyVerdict.Minor right) => left.Losses.SequenceEqual(right.Losses),
            _ => object.Equals(x, y),
        };

        public int GetHashCode(TidyVerdict obj) => obj.GetType().GetHashCode();
    }
}
