using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application.Actions;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using static Source191.Cader.Core.Tests.Application.Actions.SessionTestData;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class DeleteSessionHandlerShould
{
    private readonly FakeProcessRunner processes = Processes();
    private readonly InMemoryState store = new();
    private readonly FakeProcessRegistry registry = new();
    private readonly FakeFolders folders = new FakeFolders().WithDirectory(Repository).WithDirectory(Worktree);
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);

    private DeleteSessionHandler Handler => new(new ClaudeCli(processes, Claude), new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), store, store, new SessionTabs(store, registry), folders, Remover(folders));

    private WorktreeRemover Remover(FakeFolders disc) => new(new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), store, disc, TestSettings.Current(@"C:\repos"), clock);

    [Fact]
    public async Task DeleteASessionOutsideAWorktreeCreatedHereWithoutTouchingGit()
    {
        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Repository), forced: false, CancellationToken.None);

        processes.CapturedRequests.Single(request => request.FileName == Claude).Arguments.ShouldBe(["rm", "81cdb0f9"]);
        processes.CapturedRequests.ShouldNotContain(request => request.FileName == "git");
        outcome.ShouldBe(new DeleteSessionOutcome.Deleted(Listed.As("fix-123"), TabClosed: false));
    }

    [Fact]
    public async Task ForgetTheDeletedSessionsDescription()
    {
        await store.WriteDescriptionAsync(new DescribedSession(JobId.From("81cdb0f9"), SessionDescription.From("Chase it"), Fixtures.Noon));
        await store.WriteDescriptionAsync(new DescribedSession(JobId.From("0a1b2c3d"), SessionDescription.From("Another"), Fixtures.Noon));

        await Handler.DeleteAsync(Job(Repository), forced: false, CancellationToken.None);

        (await store.ReadDescriptionsAsync()).Select(described => described.Job).ShouldBe([JobId.From("0a1b2c3d")]);
    }

    [Fact]
    public async Task DeleteASessionAndRemoveItsCleanWorktreeAndMergedBranch()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        processes.CapturedRequests.Single(request => request.Arguments.Contains("remove")).Arguments.ShouldBe(["worktree", "remove", Worktree]);
        processes.CapturedRequests.Single(request => request.Arguments.Contains("branch")).Arguments.ShouldBe(["branch", "-D", "--", "fix-123"]);
        (await store.ReadCreatedWorktreesAsync()).ShouldBeEmpty();
        outcome.ShouldBe(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: false, FolderLeft: false));
    }

    [Fact]
    public async Task JudgeMergedAfterTheWorktreeIsRemoved()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));

        await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        List<ProcessRequest> calls = [.. processes.CapturedRequests.Where(request => request.FileName == "git")];
        int removed = calls.FindIndex(request => request.Arguments.Contains("remove"));
        removed.ShouldBeGreaterThanOrEqualTo(0);
        calls.FindIndex(request => request.Arguments.Contains("merge-base")).ShouldBeGreaterThan(removed);
    }

    [Fact]
    public async Task RemoveTheWorktreeAndBranchOfAPushedMergedSession()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        processes.CapturedRequests.Single(request => request.Arguments.Contains("branch")).Arguments.ShouldBe(["branch", "-D", "--", "fix-123"]);
        outcome.ShouldBe(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: false, FolderLeft: false));
    }

    [Fact]
    public async Task ReportTheRemovalWhenGitRefusesTheBranch()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("branch"), new ProcessResult(1, string.Empty, "error: cannot lock ref 'refs/heads/fix-123'\n"));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        DeleteSessionOutcome.RemovedWorktree removed = outcome.ShouldBeOfType<DeleteSessionOutcome.RemovedWorktree>();
        removed.Worktree.ShouldBeOfType<RemoveWorktreeOutcome.RemovedBranchNotDeleted>().Failure.ShouldContain("cannot lock ref");
    }

    [Fact]
    public async Task KeepTheWorktreeWhenItsRepositoryHasGone()
    {
        FakeFolders worktreeOnly = new FakeFolders().WithDirectory(Worktree);
        DeleteSessionHandler handler = new(new ClaudeCli(processes, Claude), new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), store, store, new SessionTabs(store, registry), worktreeOnly, Remover(worktreeOnly));
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));

        DeleteSessionOutcome outcome = await handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        outcome.ShouldBe(new DeleteSessionOutcome.KeptWorktree(Listed.As("fix-123"), new RemovalReason.RepositoryGone(FolderPath.From(Repository)), TabClosed: false));
        processes.CapturedRequests.Single(request => request.FileName == Claude).Arguments.ShouldBe(["rm", "81cdb0f9"]);
        processes.CapturedRequests.ShouldNotContain(request => request.FileName == "git");
        worktreeOnly.DirectoryExists(Worktree).ShouldBeTrue();
    }

    [Fact]
    public async Task KeepTheWorktreeWhenGitFailsToInspectIt()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("--porcelain") && request.Arguments.Contains("list"), new ProcessResult(128, string.Empty, "fatal: not a git repository"));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        RemovalReason.GitFailed reason = outcome.ShouldBeOfType<DeleteSessionOutcome.KeptWorktree>().Reason.ShouldBeOfType<RemovalReason.GitFailed>();
        reason.Message.ShouldContain("not a git repository");
        processes.CapturedRequests.Single(request => request.FileName == Claude).Arguments.ShouldBe(["rm", "81cdb0f9"]);
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("remove") || request.Arguments.Contains("prune"));
        folders.DirectoryExists(Worktree).ShouldBeTrue();
    }

    [Fact]
    public async Task KeepTheWorktreeWhileAnotherSessionRunsInIt()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, """[{"pid":51432,"cwd":"C:\\repos\\Northwind.Orders-fix-123\\src","kind":"interactive","startedAt":1792591583841,"sessionId":"82db48ec-63de-49db-9831-b8147075dc3a","name":"review-fix","status":"idle"}]""", string.Empty));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: true, CancellationToken.None);

        outcome.ShouldBe(new DeleteSessionOutcome.KeptWorktree(Listed.As("fix-123"), new RemovalReason.LiveSession(Listed.As("review-fix")), TabClosed: false));
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("remove") || request.Arguments.Contains("prune"));
        folders.DirectoryExists(Worktree).ShouldBeTrue();
    }

    [Theory]
    [InlineData(1, "error: supervisor not running")]
    [InlineData(0, "not the listing")]
    public async Task KeepTheWorktreeWhenTheSessionsCannotBeListed(int exitCode, string output)
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("agents"), new ProcessResult(exitCode, output, output));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        outcome.ShouldBe(new DeleteSessionOutcome.KeptWorktree(Listed.As("fix-123"), new RemovalReason.SessionsNotListed(), TabClosed: false));
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("remove") || request.Arguments.Contains("prune"));
        folders.DirectoryExists(Worktree).ShouldBeTrue();
    }

    [Fact]
    public async Task RemoveTheWorktreeWhenTheListingStillHoldsTheDeletedSession()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, """[{"pid":51432,"id":"81cdb0f9","sessionId":"sess-1","cwd":"C:\\repos\\Northwind.Orders-fix-123","kind":"background","startedAt":1761998400000,"name":"fix-123","status":"idle","state":"working"}]""", string.Empty));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        outcome.ShouldBe(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: false, FolderLeft: false));
    }

    [Fact]
    public async Task RemoveTheWorktreeWhenOnlyAStoppedSessionIsLeftInIt()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, """[{"id":"0a1b2c3d","sessionId":"0a1b2c3d-1111-2222-3333-444455556666","cwd":"C:\\repos\\Northwind.Orders-fix-123","kind":"background","startedAt":1761998400000,"name":"old-review","state":"stopped"}]""", string.Empty));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        outcome.ShouldBe(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: false, FolderLeft: false));
    }

    [Fact]
    public async Task KeepAWorktreeCreatedHereThatStillHasChanges()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("status"), new ProcessResult(0, " M a.cs\n", string.Empty));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("remove"));
        outcome.ShouldBeOfType<DeleteSessionOutcome.KeptWorktree>().Reason.ShouldBe(new RemovalReason.ChangesWouldBeLost(1));
    }

    [Fact]
    public async Task AskAboutTheBranchWhenItIsNotMerged()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("merge-base"), new ProcessResult(1, string.Empty, string.Empty));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        processes.CapturedRequests.ShouldContain(request => request.Arguments.Contains("remove"));
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("branch"));
        outcome.ShouldBe(new DeleteSessionOutcome.BranchNotMerged(Listed.As("fix-123"), new BranchToConfirm(FolderPath.From(Repository), BranchName.From("fix-123")), TabClosed: false, FolderLeft: false));
    }

    [Fact]
    public async Task CloseTheTabBeforeTouchingTheWorktree()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        await LiveTabAsync(store, registry, shell: 4000);
        List<string> order = [];
        registry.OnEndCleanly = shell => order.Add($"shell {shell} ended after {processes.CapturedRequests.Count(request => request.FileName == "git")} git calls");

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        order.ShouldBe(["shell 4000 ended after 0 git calls"]);
        outcome.ShouldBe(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: true, FolderLeft: false));
    }

    [Fact]
    public async Task DeleteABrokenWorktreesFolderAndPrune()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("--porcelain") && request.Arguments.Contains("list"), new ProcessResult(0, "worktree C:/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n\nworktree C:/repos/Northwind.Orders-fix-123\nHEAD b\nbranch refs/heads/fix-123\nprunable gitdir file points to non-existent location\n", string.Empty));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("status"));
        folders.DirectoryExists(Worktree).ShouldBeFalse();
        processes.CapturedRequests.ShouldContain(request => request.Arguments.Contains("prune"));
        outcome.ShouldBeOfType<DeleteSessionOutcome.RemovedWorktree>().Worktree.ShouldBeOfType<RemoveWorktreeOutcome.DeletedFolderAndPruned>().FolderName.ShouldBe("Northwind.Orders-fix-123");
    }

    [Fact]
    public async Task FinishTheWorktreeAndSayItsFolderWasLeftWhenItStaysHeld()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        GitDropsTheRegistrationWhenItFailsToRemove();
        folders.HeldOpen(Worktree);

        DeleteSessionOutcome outcome = await DeleteWhileTheClockRuns(Job(Worktree));

        processes.CapturedRequests.Where(request => request.FileName == Claude).Select(request => request.Arguments).ShouldBe([["rm", "81cdb0f9"], ["agents", "--json", "--all"]]);
        outcome.ShouldBe(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: false, FolderLeft: true));
    }

    [Fact]
    public async Task AskAboutAnUnmergedBranchAndSayTheFolderWasLeftWhenItStaysHeld()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("merge-base"), new ProcessResult(1, string.Empty, string.Empty));
        GitDropsTheRegistrationWhenItFailsToRemove();
        folders.HeldOpen(Worktree);

        DeleteSessionOutcome outcome = await DeleteWhileTheClockRuns(Job(Worktree));

        outcome.ShouldBe(new DeleteSessionOutcome.BranchNotMerged(Listed.As("fix-123"), new BranchToConfirm(FolderPath.From(Repository), BranchName.From("fix-123")), TabClosed: false, FolderLeft: true));
    }

    /// <summary>What git does when a program holds the folder: it fails on it, having already dropped the registration, so the listing no longer has the worktree.</summary>
    private void GitDropsTheRegistrationWhenItFailsToRemove()
    {
        processes.Answer(request => request.Arguments.Contains("remove"), new ProcessResult(255, string.Empty, "error: failed to delete 'C:/repos/Northwind.Orders-fix-123': Permission denied\n"));
        processes.Answer(
            request => request.Arguments.Contains("--porcelain") && request.Arguments.Contains("list") && processes.CapturedRequests.Any(earlier => earlier.Arguments.Contains("remove")),
            new ProcessResult(0, "worktree C:/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n", string.Empty));
    }

    /// <summary>Deletes with the clock moving on until the delete finishes, however long it waits for a held folder.</summary>
    private async Task<DeleteSessionOutcome> DeleteWhileTheClockRuns(Session.Background session)
    {
        Task<DeleteSessionOutcome> deletion = Handler.DeleteAsync(session, forced: false, CancellationToken.None);
        for (int tick = 0; tick < 1000 && !deletion.IsCompleted; tick++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }

        return await deletion;
    }

    private const string FixListedPrunable = "worktree C:/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n\nworktree C:/repos/Northwind.Orders-fix-123\nHEAD b\nbranch refs/heads/fix-123\nprunable gitdir file points to non-existent location\n";

    [Fact]
    public async Task KeepAWorktreeWhoseGitFileIsGoneWhileItHoldsFiles()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("--porcelain") && request.Arguments.Contains("list"), new ProcessResult(0, FixListedPrunable, string.Empty));
        foreach (int number in Enumerable.Range(1, 12))
        {
            folders.WithFile(Path.Combine(Worktree, $"work-{number}.cs"));
        }

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        processes.CapturedRequests.Where(request => request.FileName == Claude).Select(request => request.Arguments).ShouldBe([["rm", "81cdb0f9"], ["agents", "--json", "--all"]]);
        folders.DirectoryExists(Worktree).ShouldBeTrue();
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("prune") || request.Arguments.Contains("remove"));
        outcome.ShouldBe(new DeleteSessionOutcome.KeptWorktree(Listed.As("fix-123"), new RemovalReason.LeftoverFilesWouldBeLost(12, AtLeast: false), TabClosed: false));
    }

    [Fact]
    public async Task KeepAWorktreeGitListsUnderAnotherSpelling()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        processes.Answer(request => request.Arguments.Contains("--porcelain") && request.Arguments.Contains("list"), new ProcessResult(0, "worktree C:/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n\nworktree D:/real/Northwind.Orders-fix-123\nHEAD b\nbranch refs/heads/fix-123\n", string.Empty));
        folders.WithFile(Path.Combine(Worktree, "uncommitted.cs"));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        folders.DirectoryExists(Worktree).ShouldBeTrue();
        folders.FileExists(Path.Combine(Worktree, "uncommitted.cs")).ShouldBeTrue();
        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("prune") || request.Arguments.Contains("remove"));
        outcome.ShouldBeOfType<DeleteSessionOutcome.KeptWorktree>();
    }

    [Fact]
    public async Task ReportADeleteClaudeRefusedAndTouchNothing()
    {
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));
        await LiveTabAsync(store, registry, shell: 4000);
        processes.Answer(request => request.Arguments.Contains("rm"), new ProcessResult(1, string.Empty, "Session 81cdb0f9 not found"));

        DeleteSessionOutcome outcome = await Handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        processes.CapturedRequests.ShouldNotContain(request => request.FileName == "git");
        registry.EndedCleanly.ShouldBeEmpty();
        folders.DirectoryExists(Worktree).ShouldBeTrue();
        outcome.ShouldBe(new DeleteSessionOutcome.NotDeleted(Listed.As("fix-123"), "Session 81cdb0f9 not found", TabClosed: false));
    }

    [Fact]
    public async Task NotWalkTheFilesOfAWorktreeThatIsHealthy()
    {
        folders.WithFile(Path.Combine(Worktree, "Program.cs"));
        FoldersThatCountWalks counting = new(folders);
        DeleteSessionHandler handler = new(new ClaudeCli(processes, Claude), new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), store, store, new SessionTabs(store, registry), counting, Remover(folders));
        await store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(Worktree), BranchName.From("fix-123"), FolderPath.From(Repository), Fixtures.Noon));

        await handler.DeleteAsync(Job(Worktree), forced: false, CancellationToken.None);

        counting.Walks.ShouldBe(0);
    }
}