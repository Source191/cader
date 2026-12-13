using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using static Source191.Cader.Core.Tests.Application.Actions.WorktreeTestData;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class RemoveWorktreeHandlerShould
{
    private readonly FakeProcessRunner processes = Processes();
    private readonly FakeFolders folders = new();
    private readonly InMemoryState store = new();
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);

    private RemoveWorktreeHandler Handler => new(store, folders, new WorktreeRemover(new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), store, folders, TestSettings.Current(Root), clock));

    [Fact]
    public async Task WaitForAFolderThatIsLetGoAndRemoveTheWorktreeAsUsual()
    {
        processes.Answer(request => request.Arguments.Contains("remove"), FolderInUse);
        folders.WithDirectory(Worktree).HeldOpenFor(Worktree, attempts: 2);

        RemoveWorktreeOutcome outcome = await RemoveWhileTheClockRuns(Row(WorktreeHealthKind.Ok));

        outcome.ShouldBe(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", new BranchToConfirm(FolderPath.From(Repository), BranchName.From("fix-123")), CreatedHere: false, FolderLeft: false));
        folders.DirectoryExists(Worktree).ShouldBeFalse();
        GitCalls(processes).Count(request => request.Arguments.Contains("remove")).ShouldBe(1);
    }

    [Fact]
    public async Task RemoveACleanWorktreeAndOfferToDeleteAHandMadeBranch()
    {
        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Ok), forced: false, CancellationToken.None);

        GitCalls(processes).Single(request => request.Arguments.Contains("remove")).ShouldSatisfyAllConditions(
            request => request.WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository)),
            request => request.Arguments.ShouldBe(["worktree", "remove", Worktree]));
        outcome.ShouldBe(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", new BranchToConfirm(FolderPath.From(Repository), BranchName.From("fix-123")), CreatedHere: false, FolderLeft: false));
    }

    [Fact]
    public async Task RemoveADetachedWorktreeWithoutAskingAboutAnyBranch()
    {
        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Ok, head: new Head.Detached()), forced: false, CancellationToken.None);

        outcome.ShouldBe(new RemoveWorktreeOutcome.Removed("Northwind.Orders-fix-123", FolderLeft: false));
        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("branch"));
    }

    [Fact]
    public async Task RemoveAWorktreeWhoseHeadGitDidNotName()
    {
        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Ok, head: new Head.Unknown()), forced: false, CancellationToken.None);

        outcome.ShouldBe(new RemoveWorktreeOutcome.Removed("Northwind.Orders-fix-123", FolderLeft: false));
        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("branch"));
    }

    [Fact]
    public async Task ReportALeftoverFolderHeldOpenAsInUse()
    {
        string folder = Path.Combine(Root, "Northwind.Orders-stale");
        folders.WithDirectory(folder).HeldOpen(folder);

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Broken, folder, head: new Head.Unknown()), forced: false, CancellationToken.None);

        outcome.ShouldBe(new RemoveWorktreeOutcome.InUse("Northwind.Orders-stale"));
        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("prune"));
    }

    [Fact]
    public async Task StillRefuseAFolderOutsideTheRootsThatIsHeldOpen()
    {
        const string archive = @"D:\Northwind.Archive";
        folders.WithDirectory(archive).HeldOpen(archive);

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Broken, archive, head: new Head.Unknown()), forced: false, CancellationToken.None);

        outcome.ShouldBe(new RemoveWorktreeOutcome.Refused(new RemovalReason.OutsideTheRoots(FolderPath.From(archive))));
    }

    [Fact]
    public async Task FinishTheRemovalAndSayTheFolderWasLeftWhenItStaysHeld()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("remove"), FolderInUse);
        folders.WithDirectory(Worktree).HeldOpen(Worktree);

        RemoveWorktreeOutcome outcome = await RemoveWhileTheClockRuns(Row(WorktreeHealthKind.Ok));

        outcome.ShouldBe(new RemoveWorktreeOutcome.RemovedAndDeletedBranch("Northwind.Orders-fix-123", BranchName.From("fix-123"), FolderLeft: true));
        GitCalls(processes).Single(request => request.Arguments.Contains("branch")).Arguments.ShouldBe(["branch", "-D", "--", "fix-123"]);
        (await store.ReadCreatedWorktreesAsync()).ShouldBeEmpty();
        folders.DirectoryExists(Worktree).ShouldBeTrue();
    }

    [Theory]
    [InlineData(19, false)]
    [InlineData(20, true)]
    public async Task WaitAboutFiveSecondsForAHeldFolder(int heldAttempts, bool folderLeft)
    {
        processes.Answer(request => request.Arguments.Contains("remove"), FolderInUse);
        folders.WithDirectory(Worktree).HeldOpenFor(Worktree, heldAttempts);

        RemoveWorktreeOutcome outcome = await RemoveWhileTheClockRuns(Row(WorktreeHealthKind.Ok));

        outcome.ShouldBe(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", new BranchToConfirm(FolderPath.From(Repository), BranchName.From("fix-123")), CreatedHere: false, FolderLeft: folderLeft));
        folders.DirectoryExists(Worktree).ShouldBe(folderLeft);
    }

    [Fact]
    public async Task TouchNothingWhenGitStillListsTheWorktree()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("remove"), FolderInUse);
        processes.Answer(request => request.Arguments.Contains("--porcelain"), new ProcessResult(0, "worktree C:/Users/me/source/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n\nworktree C:/Users/me/source/repos/Northwind.Orders-fix-123\nHEAD b\nbranch refs/heads/fix-123\n", string.Empty));
        folders.WithFile(Path.Combine(Worktree, "Program.cs"));

        RemoveWorktreeOutcome outcome = await RemoveWhileTheClockRuns(Row(WorktreeHealthKind.Ok));

        outcome.ShouldBe(new RemoveWorktreeOutcome.InUse("Northwind.Orders-fix-123"));
        folders.FileExists(Path.Combine(Worktree, "Program.cs")).ShouldBeTrue();
        (await store.ReadCreatedWorktreesAsync()).ShouldNotBeEmpty();
        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("branch"));
    }

    [Fact]
    public async Task AskAboutAHandMadeBranchWhenTheFolderStaysHeld()
    {
        processes.Answer(request => request.Arguments.Contains("remove"), FolderInUse);
        folders.WithDirectory(Worktree).HeldOpen(Worktree);

        RemoveWorktreeOutcome outcome = await RemoveWhileTheClockRuns(Row(WorktreeHealthKind.Ok));

        outcome.ShouldBe(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", new BranchToConfirm(FolderPath.From(Repository), BranchName.From("fix-123")), CreatedHere: false, FolderLeft: true));
        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("branch"));
    }

    [Fact]
    public async Task LeaveAHeldFolderOutsideTheRootsUntouchedAndStillFinish()
    {
        const string archive = @"D:\Northwind.Archive";
        processes.Answer(request => request.Arguments.Contains("remove"), FolderInUse);
        folders.WithDirectory(archive);

        RemoveWorktreeOutcome outcome = await RemoveWhileTheClockRuns(Row(WorktreeHealthKind.Ok, archive));

        outcome.ShouldBe(new RemoveWorktreeOutcome.BranchKept("Northwind.Archive", new BranchToConfirm(FolderPath.From(Repository), BranchName.From("fix-123")), CreatedHere: false, FolderLeft: true));
        folders.DirectoryExists(archive).ShouldBeTrue("a folder outside the roots is never deleted");
    }

    [Fact]
    public async Task DeleteTheBranchWhenCreatedHereAndMerged()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Ok), forced: false, CancellationToken.None);

        GitCalls(processes).Single(request => request.Arguments.Contains("branch")).Arguments.ShouldBe(["branch", "-D", "--", "fix-123"]);
        outcome.ShouldBe(new RemoveWorktreeOutcome.RemovedAndDeletedBranch("Northwind.Orders-fix-123", BranchName.From("fix-123"), FolderLeft: false));
        (await store.ReadCreatedWorktreesAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task JudgeMergedAfterTheWorktreeIsRemoved()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));

        await Handler.RemoveAsync(Row(WorktreeHealthKind.Ok), forced: false, CancellationToken.None);

        List<ProcessRequest> calls = [.. GitCalls(processes)];
        int removed = calls.FindIndex(request => request.Arguments.Contains("remove"));
        int judged = calls.FindIndex(request => request.Arguments.Contains("merge-base"));
        removed.ShouldBeGreaterThanOrEqualTo(0);
        judged.ShouldBeGreaterThan(removed);
    }

    [Fact]
    public async Task NotAskWhetherAHandMadeBranchIsMerged()
    {
        await Handler.RemoveAsync(Row(WorktreeHealthKind.Ok), forced: false, CancellationToken.None);

        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("merge-base"), "a branch Cader did not create is offered for deletion whether merged or not");
    }

    [Fact]
    public async Task ReportTheRemovalWhenGitRefusesTheBranch()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("branch"), new ProcessResult(1, string.Empty, "error: cannot lock ref 'refs/heads/fix-123'\n"));

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Ok), forced: false, CancellationToken.None);

        RemoveWorktreeOutcome.RemovedBranchNotDeleted kept = outcome.ShouldBeOfType<RemoveWorktreeOutcome.RemovedBranchNotDeleted>();
        kept.FolderName.ShouldBe("Northwind.Orders-fix-123");
        kept.Branch.ShouldBe(BranchName.From("fix-123"));
        kept.Failure.ShouldContain("cannot lock ref");
        kept.FolderLeft.ShouldBeFalse();
        (await store.ReadCreatedWorktreesAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task AskWhenTheMergeCheckFails()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("merge-base"), new ProcessResult(128, string.Empty, "fatal: Not a valid object name origin/main"));

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Ok), forced: false, CancellationToken.None);

        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("branch"));
        outcome.ShouldBe(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", new BranchToConfirm(FolderPath.From(Repository), BranchName.From("fix-123")), CreatedHere: true, FolderLeft: false));
    }

    [Fact]
    public async Task KeepAnUnmergedBranchCreatedHereAndSaySo()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("merge-base"), new ProcessResult(1, string.Empty, string.Empty));

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Ok), forced: false, CancellationToken.None);

        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("branch"));
        outcome.ShouldBe(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", new BranchToConfirm(FolderPath.From(Repository), BranchName.From("fix-123")), CreatedHere: true, FolderLeft: false));
    }

    [Fact]
    public async Task RefuseWhenTheRulesSayNoAndTouchNothing()
    {
        WorktreeRow dirty = Row(WorktreeHealthKind.Ok) with { DirtyFiles = 3 };

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(dirty, forced: false, CancellationToken.None);

        outcome.ShouldBe(new RemoveWorktreeOutcome.Refused(new RemovalReason.ChangesWouldBeLost(3)));
        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("remove"));
    }

    [Fact]
    public async Task ForceThroughGitWhenAsked()
    {
        WorktreeRow dirty = Row(WorktreeHealthKind.Ok) with { DirtyFiles = 3 };

        await Handler.RemoveAsync(dirty, forced: true, CancellationToken.None);

        GitCalls(processes).Single(request => request.Arguments.Contains("remove")).Arguments.ShouldBe(["worktree", "remove", "--force", Worktree]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefuseAnElsewhereRowAndTouchNothing(bool forced)
    {
        string folder = Path.Combine(Root, "Northwind.Ledger-fix");
        folders.WithFile(Path.Combine(folder, "notes.txt"));
        WorktreeRow elsewhere = Row(WorktreeHealthKind.Elsewhere, folder) with { DirtyFiles = 3 };

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(elsewhere, forced, CancellationToken.None);

        outcome.ShouldBe(new RemoveWorktreeOutcome.Refused(new RemovalReason.RepositoryOutsideRoots()));
        folders.DirectoryExists(folder).ShouldBeTrue();
        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("remove") || request.Arguments.Contains("prune"));
    }

    [Fact]
    public async Task DeleteABrokenLeftoverFolderAndPruneItsOwner()
    {
        string folder = Path.Combine(Root, "Northwind.Orders-stale");
        folders.WithDirectory(folder);
        processes.AnswerInTurn(request => request.Arguments.Contains("--porcelain"), new ProcessResult(0, "worktree C:/a\nHEAD a\nbranch refs/heads/main\n\nworktree C:/b\nHEAD b\nbranch refs/heads/x\n", string.Empty), new ProcessResult(0, "worktree C:/a\nHEAD a\nbranch refs/heads/main\n", string.Empty));

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Broken, folder, head: new Head.Unknown()), forced: false, CancellationToken.None);

        folders.DirectoryExists(folder).ShouldBeFalse();
        GitCalls(processes).ShouldContain(request => request.Arguments.Contains("prune"));
        outcome.ShouldBe(new RemoveWorktreeOutcome.DeletedFolderAndPruned("Northwind.Orders-stale", 1, "Northwind.Orders"));
    }

    [Fact]
    public async Task KeepTheRecordAndTheBranchWhenGitRefusesTheRemoval()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("remove"), new ProcessResult(128, string.Empty, "fatal: 'C:/Users/me/source/worktrees/Northwind.Orders-fix-123' contains modified or untracked files, use --force to delete it\n"));

        await Should.ThrowAsync<GitException>(() => Handler.RemoveAsync(Row(WorktreeHealthKind.Ok), forced: false, CancellationToken.None));

        (await store.ReadCreatedWorktreesAsync()).Count.ShouldBe(1);
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("branch"));
    }

    [Fact]
    public async Task DeleteABrokenLeftoverWithoutPruningWhenItsRepositoryHasGone()
    {
        string folder = Path.Combine(Root, "Northwind.Orders-stale");
        folders.WithDirectory(folder);

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Broken, folder, head: new Head.Unknown(), ownerExists: false), forced: false, CancellationToken.None);

        folders.DirectoryExists(folder).ShouldBeFalse();
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("prune"));
        outcome.ShouldBe(new RemoveWorktreeOutcome.DeletedFolder("Northwind.Orders-stale"));
    }

    [Fact]
    public async Task ReportTheDeletedFolderWhenThePruneFails()
    {
        string folder = Path.Combine(Root, "Northwind.Orders-stale");
        folders.WithDirectory(folder);
        processes.Answer(request => request.Arguments.Contains("prune"), new ProcessResult(128, string.Empty, "fatal: unable to read index\n"));

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Broken, folder, head: new Head.Unknown()), forced: false, CancellationToken.None);

        folders.DirectoryExists(folder).ShouldBeFalse();
        outcome.ShouldBe(new RemoveWorktreeOutcome.DeletedFolder("Northwind.Orders-stale"));
    }

    [Fact]
    public async Task DeleteAnOrphanFolderWithoutTouchingGit()
    {
        string folder = Path.Combine(Root, "fix-service-tests");
        folders.WithDirectory(folder);

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Orphan, folder, head: new Head.Unknown()), forced: false, CancellationToken.None);

        folders.DirectoryExists(folder).ShouldBeFalse();
        GitCalls(processes).ShouldBeEmpty();
        outcome.ShouldBe(new RemoveWorktreeOutcome.DeletedFolder("fix-service-tests"));
    }

    [Fact]
    public async Task ReadTheFolderWhenTheKeyIsPressed()
    {
        string folder = Path.Combine(Root, "Northwind.Orders-stale");
        folders.WithFile(Path.Combine(folder, "a.txt")).WithFile(Path.Combine(folder, "b.txt")).WithFile(Path.Combine(folder, "c.txt"));
        WorktreeRow scannedEmpty = Row(WorktreeHealthKind.Broken, folder, head: new Head.Unknown());

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(scannedEmpty, forced: false, CancellationToken.None);

        outcome.ShouldBe(new RemoveWorktreeOutcome.Refused(new RemovalReason.LeftoverFilesWouldBeLost(3, AtLeast: false)));
        folders.DirectoryExists(folder).ShouldBeTrue();
        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("prune"));
    }

    [Fact]
    public async Task RefuseAnEmptyLeftoverThatHasGainedFilesSinceTheScan()
    {
        string folder = Path.Combine(Root, "Northwind.Orders.worktrees");
        folders.WithFile(Path.Combine(folder, "a.txt"));

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Empty, folder, head: new Head.Unknown()), forced: false, CancellationToken.None);

        outcome.ShouldBe(new RemoveWorktreeOutcome.Refused(new RemovalReason.LeftoverFilesWouldBeLost(1, AtLeast: false)));
        folders.DirectoryExists(folder).ShouldBeTrue();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefuseAFolderOutsideTheRoots(bool forced)
    {
        const string archive = @"D:\Northwind.Archive";
        folders.WithDirectory(archive);

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Broken, archive, head: new Head.Unknown()), forced, CancellationToken.None);

        outcome.ShouldBe(new RemoveWorktreeOutcome.Refused(new RemovalReason.OutsideTheRoots(FolderPath.From(archive))));
        folders.DirectoryExists(archive).ShouldBeTrue();
        GitCalls(processes).ShouldNotContain(request => request.Arguments.Contains("prune"));
    }

    [Fact]
    public async Task RefuseToDeleteARootItself()
    {
        folders.WithDirectory(Root);

        RemoveWorktreeOutcome outcome = await Handler.RemoveAsync(Row(WorktreeHealthKind.Orphan, Root, head: new Head.Unknown()), forced: true, CancellationToken.None);

        outcome.ShouldBe(new RemoveWorktreeOutcome.Refused(new RemovalReason.OutsideTheRoots(FolderPath.From(Root))));
        folders.DirectoryExists(Root).ShouldBeTrue();
    }

    /// <summary>What git says when a program holds the worktree's folder, after deleting everything else.</summary>
    private static ProcessResult FolderInUse => new(255, string.Empty, "error: failed to delete 'C:/Users/me/source/repos/Northwind.Orders-fix-123': Permission denied\n");

    /// <summary>Removes with the clock moving on until the removal finishes, however long it waits for a held folder.</summary>
    private async Task<RemoveWorktreeOutcome> RemoveWhileTheClockRuns(WorktreeRow row)
    {
        Task<RemoveWorktreeOutcome> removal = Handler.RemoveAsync(row, forced: false, CancellationToken.None);
        for (int tick = 0; tick < 1000 && !removal.IsCompleted; tick++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }

        return await removal;
    }

    [Fact]
    public async Task TouchNothingWhenGitCannotSayWhetherItStillListsTheWorktree()
    {
        processes.Answer(request => request.Arguments.Contains("remove"), FolderInUse);
        processes.Answer(request => request.Arguments.Contains("--porcelain"), new ProcessResult(128, string.Empty, "fatal: not a git repository"));
        folders.WithFile(Path.Combine(Worktree, "Program.cs"));

        RemoveWorktreeOutcome outcome = await RemoveWhileTheClockRuns(Row(WorktreeHealthKind.Ok));

        outcome.ShouldBe(new RemoveWorktreeOutcome.InUse("Northwind.Orders-fix-123"));
        folders.FileExists(Path.Combine(Worktree, "Program.cs")).ShouldBeTrue();
    }

    [Fact]
    public async Task WaitAQuarterOfASecondBetweenTriesAtAHeldFolder()
    {
        processes.Answer(request => request.Arguments.Contains("remove"), FolderInUse);
        folders.WithDirectory(Worktree).HeldOpenFor(Worktree, attempts: 1);
        WaitingClock waiting = new(Fixtures.Noon);
        RemoveWorktreeHandler handler = new(store, folders, new WorktreeRemover(new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), store, folders, TestSettings.Current(Root), waiting));

        Task<RemoveWorktreeOutcome> removal = handler.RemoveAsync(Row(WorktreeHealthKind.Ok), forced: false, CancellationToken.None);
        TimeSpan wait = await waiting.FirstWaitAsync().WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        wait.ShouldBe(TimeSpan.FromMilliseconds(250));
        folders.DeleteAttempts.ShouldBe(1, "the second try waits for the clock");
        folders.DirectoryExists(Worktree).ShouldBeTrue();
        waiting.Advance(TimeSpan.FromMilliseconds(250));
        await removal.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        folders.DeleteAttempts.ShouldBe(2);
        folders.DirectoryExists(Worktree).ShouldBeFalse();
    }

    [Fact]
    public async Task NotReadTheFilesOfAWorktreeGitStillKnows()
    {
        folders.WithFile(Path.Combine(Worktree, "Program.cs"));
        FoldersThatCountWalks counting = new(folders);
        RemoveWorktreeHandler handler = new(store, counting, new WorktreeRemover(new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), store, folders, TestSettings.Current(Root), clock));

        await handler.RemoveAsync(Row(WorktreeHealthKind.Ok), forced: false, CancellationToken.None);

        counting.Walks.ShouldBe(0);
    }
}