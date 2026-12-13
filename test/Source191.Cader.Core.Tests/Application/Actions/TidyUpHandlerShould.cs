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
using static Source191.Cader.Core.Tests.Application.Actions.WorktreeTestData;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class TidyUpHandlerShould
{
    private const string Claude = @"C:\Users\me\.local\bin\claude.exe";
    private const string Leftover = @"C:\Users\me\source\repos\Northwind.Orders-old";
    private const string GoneFolder = @"C:\Users\me\source\repos\Northwind.Orders-old-spike";

    private const string RunningInWorktree = """
        [{"pid":7001,"id":"0a1b2c3d","cwd":"C:\\Users\\me\\source\\repos\\Northwind.Orders-fix-123","kind":"background","startedAt":1,"sessionId":"0a1b2c3d-1111","name":"fix-123","status":"busy","state":"working"}]
        """;

    private readonly FakeProcessRunner processes = Processes().Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, "[]", string.Empty));
    private readonly FakeFolders folders = new FakeFolders().WithDirectory(Repository).WithDirectory(Worktree).WithDirectory(Leftover);
    private readonly InMemoryState store = new();
    private readonly FakeProcessRegistry registry = new();
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private const string StoppedInWorktree = """
        [{"id":"81cdb0f9","sessionId":"sess-1","cwd":"C:\\Users\\me\\source\\repos\\Northwind.Orders-fix-123","kind":"background","startedAt":1761998400000,"name":"fix-123","state":"stopped"}]
        """;

    private readonly DiagnosticLog log;

    public TidyUpHandlerShould()
    {
        log = new DiagnosticLog(clock, []);
    }

    private TidyUpHandler Handler
    {
        get
        {
            GitCli git = new(processes, "git", new FakeTimeProvider(Fixtures.Noon));
            WorktreeRemover remover = new(git, store, folders, TestSettings.Current(Root), clock);

            return new TidyUpHandler(new ClaudeCli(processes, Claude), git, store, store, new SessionTabs(store, registry), new RemoveWorktreeHandler(store, folders, remover), remover, log);
        }
    }

    [Fact]
    public async Task DeleteAnEmptyLeftoverFolder()
    {
        TidyUpOutcome outcome = await TidyAsync(LeftoverLine());

        folders.DirectoryExists(Leftover).ShouldBeFalse();
        outcome.ShouldBe(new TidyUpOutcome(new TidyCounts(Worktrees: 0, Branches: 0, Folders: 1, Sessions: 0), []), new OutcomeComparer());
    }

    [Fact]
    public async Task KeepALeftoverAFileWasWrittenIntoSinceTheScan()
    {
        folders.WithFile(Path.Combine(Leftover, "notes.txt"));

        TidyUpOutcome outcome = await TidyAsync(LeftoverLine());

        folders.DirectoryExists(Leftover).ShouldBeTrue();
        outcome.ShouldBe(new TidyUpOutcome(TidyCounts.None, [new KeptLine("Northwind.Orders-old", new KeptBecause.Refused(new RemovalReason.LeftoverFilesWouldBeLost(1, AtLeast: false)))]), new OutcomeComparer());
    }

    [Fact]
    public async Task DeleteABranchCheckedOutNowhereWithForce()
    {
        TidyUpOutcome outcome = await TidyAsync(BranchLine("spike-refunds"));

        GitCalls(processes).Single(request => request.Arguments.Contains("branch")).Arguments.ShouldBe(["branch", "-D", "--", "spike-refunds"]);
        outcome.ShouldBe(new TidyUpOutcome(new TidyCounts(Worktrees: 0, Branches: 1, Folders: 0, Sessions: 0), []), new OutcomeComparer());
    }

    [Fact]
    public async Task RemoveASessionWhoseFolderHasGoneAndForgetItsDescription()
    {
        await store.WriteDescriptionAsync(new DescribedSession(JobId.From("81cdb0f9"), SessionDescription.From("Chase it"), Fixtures.Noon));
        Session.Background stale = Stopped(GoneFolder);

        TidyUpOutcome outcome = await TidyAsync(new TidyLine.Item("session|81cdb0f9", TidyGroup.Sessions, "old-spike", new TidyVerdict.Ready(), new TidyTarget.StaleSession(stale)));

        processes.CapturedRequests.Single(request => request.FileName == Claude && request.Arguments.Contains("rm")).Arguments.ShouldBe(["rm", "81cdb0f9"]);
        (await store.ReadDescriptionsAsync()).ShouldBeEmpty();
        outcome.ShouldBe(new TidyUpOutcome(new TidyCounts(Worktrees: 0, Branches: 0, Folders: 0, Sessions: 1), []), new OutcomeComparer());
    }

    [Fact]
    public async Task DeleteAWorktreesStoppedSessionsBeforeRemovingIt()
    {
        processes.Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, StoppedInWorktree, string.Empty));

        TidyUpOutcome outcome = await TidyAsync(WorktreeLine(Stopped(Worktree)));

        List<ProcessRequest> calls = [.. processes.CapturedRequests];
        int removedSession = calls.FindIndex(request => request.FileName == Claude && request.Arguments.Contains("rm"));
        int removedWorktree = calls.FindIndex(request => request.Arguments.Contains("remove"));
        removedSession.ShouldBeGreaterThanOrEqualTo(0);
        removedWorktree.ShouldBeGreaterThan(removedSession);
        outcome.ShouldBe(new TidyUpOutcome(new TidyCounts(Worktrees: 1, Branches: 0, Folders: 0, Sessions: 1), []), new OutcomeComparer());
    }

    [Fact]
    public async Task RemoveAWorktreeWhoseStoppedSessionWasRemovedSinceTheScan()
    {
        TidyUpOutcome outcome = await TidyAsync(WorktreeLine(Stopped(Worktree)));

        processes.CapturedRequests.ShouldNotContain(request => request.FileName == Claude && request.Arguments.Contains("rm"));
        outcome.ShouldBe(new TidyUpOutcome(new TidyCounts(Worktrees: 1, Branches: 0, Folders: 0, Sessions: 0), []), new OutcomeComparer());
    }

    [Fact]
    public async Task DeleteTheBranchOfAWorktreeTheRemoverWouldHaveAskedAbout()
    {
        TidyUpOutcome outcome = await TidyAsync(WorktreeLine());

        GitCalls(processes).Single(request => request.Arguments.Contains("remove")).Arguments.ShouldBe(["worktree", "remove", Worktree]);
        GitCalls(processes).Single(request => request.Arguments.Contains("branch")).Arguments.ShouldBe(["branch", "-D", "--", "fix-123"]);
        outcome.ShouldBe(new TidyUpOutcome(new TidyCounts(Worktrees: 1, Branches: 0, Folders: 0, Sessions: 0), []), new OutcomeComparer());
    }

    [Fact]
    public async Task KeepAWorktreeASessionHasStartedRunningIn()
    {
        processes.Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, RunningInWorktree, string.Empty));

        TidyUpOutcome outcome = await TidyAsync(WorktreeLine());

        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("remove"));
        outcome.ShouldBe(new TidyUpOutcome(TidyCounts.None, [new KeptLine("Northwind.Orders-fix-123", new KeptBecause.Refused(new RemovalReason.LiveSession(Listed.As("fix-123"))))]), new OutcomeComparer());
    }

    [Fact]
    public async Task KeepAWorktreeWhoseStoppedSessionClaudeCodeWillNotRemove()
    {
        processes.Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, StoppedInWorktree, string.Empty));
        processes.Answer(request => request.FileName == Claude && request.Arguments.Contains("rm"), new ProcessResult(1, string.Empty, "Error: no such job\n"));

        TidyUpOutcome outcome = await TidyAsync(WorktreeLine(Stopped(Worktree)));

        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("remove"));
        outcome.ShouldBe(new TidyUpOutcome(TidyCounts.None, [new KeptLine("Northwind.Orders-fix-123", new KeptBecause.Failed())]), new OutcomeComparer());
    }

    [Fact]
    public async Task KeepALineGitRefusesLogTheFailureWithoutItsNameAndGoOn()
    {
        processes.Answer(request => request.Arguments.Contains("branch") && request.Arguments.Contains("spike-refunds"), new ProcessResult(1, string.Empty, "error: cannot lock ref 'refs/heads/spike-refunds'\n"));

        TidyUpOutcome outcome = await TidyAsync(BranchLine("spike-refunds"), LeftoverLine());

        outcome.ShouldBe(new TidyUpOutcome(new TidyCounts(Worktrees: 0, Branches: 0, Folders: 1, Sessions: 0), [new KeptLine("spike-refunds", new KeptBecause.Failed())]), new OutcomeComparer());
        Failed failed = log.Snapshot().ShouldHaveSingleItem().Event.ShouldBeOfType<Failed>();
        failed.Site.ShouldBe(FailureSite.TidyUp);
        failed.ToString().ShouldNotContain("spike-refunds");
    }

    private async Task<TidyUpOutcome> TidyAsync(params TidyLine.Item[] items)
    {
        return await Handler.TidyAsync(new TidyUp(items), CancellationToken.None);
    }

    private static TidyLine.Item LeftoverLine() =>
        new(Leftover, TidyGroup.LeftoverFolders, "Northwind.Orders-old", new TidyVerdict.Ready(), new TidyTarget.Leftover(Row(WorktreeHealthKind.Empty, Leftover, new Head.Unknown())));

    private static TidyLine.Item BranchLine(string branch)
    {
        WorktreeRow row = new(FolderPath.From(Repository), FolderPath.From(Repository), new Head.OnBranch(BranchName.From(branch)), new WorktreeHealth(WorktreeHealthKind.Branch, new HealthReason.CheckedOutNowhere()), 0, 0, new LastCommit.Unknown(), new WorktreeSession.None(), 0, OwnerExists: true, FolderExists: true);

        return new TidyLine.Item(row.Key, TidyGroup.Branches, branch, new TidyVerdict.Ready(), new TidyTarget.Branch(row));
    }

    private static TidyLine.Item WorktreeLine(params Session.Background[] stopped) =>
        new(Worktree, TidyGroup.Worktrees, "Northwind.Orders-fix-123", new TidyVerdict.Ready(), new TidyTarget.Worktree(Row(WorktreeHealthKind.Ok), stopped));

    private static Session.Background Stopped(string folder) =>
        new(SessionId.From("sess-1"), JobId.From("81cdb0f9"), Listed.As("fix-123"), FolderPath.From(folder), Fixtures.Noon.AddDays(-2), DisplayState.Stopped, new JobProcess.None());

    /// <summary>The outcome holds a list, which a record compares by reference, so its kept lines are compared in order.</summary>
    private sealed class OutcomeComparer : IEqualityComparer<TidyUpOutcome>
    {
        public bool Equals(TidyUpOutcome? x, TidyUpOutcome? y) => x is not null && y is not null && x.Counts == y.Counts && x.Kept.SequenceEqual(y.Kept);

        public int GetHashCode(TidyUpOutcome obj) => obj.Counts.GetHashCode();
    }
}
