using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Infrastructure.Tests;

public sealed class GitCliShould
{
    private const string Repository = @"C:\repos\Northwind.Orders";
    private const string Worktree = @"C:\repos\Northwind.Orders-fix-123";

    private readonly FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));

    private GitCli Git => new(processes, "git", TimeProvider.System);

    private ProcessRequest Only => processes.CapturedRequests.Single();

    [Fact]
    public async Task RunTheExecutableItWasGiven()
    {
        GitCli git = new(processes, @"C:\Program Files\Git\cmd\git.exe", TimeProvider.System);

        await git.CurrentBranchAsync(Worktree, CancellationToken.None);

        Only.FileName.ShouldBe(@"C:\Program Files\Git\cmd\git.exe");
    }

    [Fact]
    public async Task ReportAWorktreeFolderInUse()
    {
        processes.AnswerAll(new ProcessResult(255, string.Empty, "error: failed to delete 'C:/Users/me/source/worktrees/Northwind.Orders-fix': Permission denied\n"));

        GitException exception = await Should.ThrowAsync<GitException>(() => Git.RemoveWorktreeAsync(Repository, Worktree, force: false, CancellationToken.None));

        exception.InUse.ShouldBeTrue();
    }

    [Fact]
    public async Task ReportAnOrdinaryRemovalFailureAsNotInUse()
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, "fatal: 'C:/repos/Northwind.Orders-fix-123' contains modified or untracked files, use --force to delete it\n"));

        GitException exception = await Should.ThrowAsync<GitException>(() => Git.RemoveWorktreeAsync(Repository, Worktree, force: false, CancellationToken.None));

        exception.InUse.ShouldBeFalse();
    }

    [Fact]
    public async Task ListWorktreesWithPorcelainOutputInTheRepository()
    {
        processes.AnswerAll(new ProcessResult(0, "worktree C:/repos/Northwind.Orders\nHEAD abc\nbranch refs/heads/main\n", string.Empty));

        IReadOnlyList<GitWorktreeEntry> entries = await Git.ListWorktreesAsync(Repository, CancellationToken.None);

        Only.ShouldSatisfyAllConditions(
            request => request.FileName.ShouldBe("git"),
            request => request.WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository)),
            request => request.Arguments.ShouldBe(["worktree", "list", "--porcelain"]));
        entries.Single().Head.ShouldBe(new Head.OnBranch(BranchName.From("main")));
    }

    [Fact]
    public async Task AddAWorktreeOnANewBranchFromTheBase()
    {
        await Git.AddWorktreeAsync(Repository, Worktree, "fix-123", "origin/main", CancellationToken.None);

        Only.Arguments.ShouldBe(["worktree", "add", Worktree, "-b", "fix-123", "origin/main"]);
    }

    [Fact]
    public async Task ThrowWhenGitRefusesToAddAWorktree()
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, "fatal: 'fix-123' is already checked out"));

        GitException exception = await Should.ThrowAsync<GitException>(() => Git.AddWorktreeAsync(Repository, Worktree, "fix-123", "origin/main", CancellationToken.None));

        exception.Message.ShouldContain("already checked out");
    }

    /// <summary>The commands (list worktrees, remove, prune, count, delete, list ignored files): a non-zero exit is a GitException naming the command and git's words.</summary>
    [Theory]
    [InlineData("list worktrees")]
    [InlineData("remove a worktree")]
    [InlineData("prune")]
    [InlineData("count changed files")]
    [InlineData("count unpushed commits")]
    [InlineData("delete a branch")]
    [InlineData("list ignored files")]
    public async Task ThrowAGitExceptionWhenACommandFails(string command)
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, "fatal: not a git repository"));

        Task run = command switch
        {
            "list worktrees" => Git.ListWorktreesAsync(Repository, CancellationToken.None),
            "remove a worktree" => Git.RemoveWorktreeAsync(Repository, Worktree, force: false, CancellationToken.None),
            "prune" => Git.PruneWorktreesAsync(Repository, CancellationToken.None),
            "count changed files" => Git.CountChangedFilesAsync(Worktree, CancellationToken.None),
            "count unpushed commits" => Git.CountUnpushedCommitsAsync(Worktree, CancellationToken.None),
            "delete a branch" => Git.DeleteBranchAsync(Repository, "fix-123", force: false, CancellationToken.None),
            "list ignored files" => Git.ListIgnoredFilesAsync(Repository, CancellationToken.None),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command, "no such command in this test"),
        };

        GitException exception = await Should.ThrowAsync<GitException>(() => run);
        exception.Message.ShouldContain("not a git repository");
    }

    [Fact]
    public async Task ThrowAGitExceptionWhenTheUnpushedCountIsNotANumber()
    {
        processes.AnswerAll(new ProcessResult(0, string.Empty, string.Empty));

        GitException exception = await Should.ThrowAsync<GitException>(() => Git.CountUnpushedCommitsAsync(Worktree, CancellationToken.None));

        exception.Message.ShouldContain("rev-list");
    }

    /// <summary>The queries (current branch, main checkout): a non-zero exit is no answer, not an error.</summary>
    [Fact]
    public async Task AnswerNullWhenAQueryFails()
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, "fatal: not a git repository"));

        (await Git.CurrentBranchAsync(Worktree, CancellationToken.None)).ShouldBeNull();
        (await Git.MainCheckoutOfAsync(Worktree, CancellationToken.None)).ShouldBeNull();
    }

    [Theory]
    [InlineData(false, new[] { "worktree", "remove", Worktree })]
    [InlineData(true, new[] { "worktree", "remove", "--force", Worktree })]
    public async Task RemoveAWorktreeForcingOnlyWhenAsked(bool force, string[] expected)
    {
        await Git.RemoveWorktreeAsync(Repository, Worktree, force, CancellationToken.None);

        Only.Arguments.ShouldBe(expected);
    }

    [Fact]
    public async Task CountPrunedRegistrationsByComparingTheListingsEitherSide()
    {
        const string two = "worktree C:/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n\nworktree C:/repos/Northwind.Orders-old\nHEAD b\nbranch refs/heads/old\n";
        const string one = "worktree C:/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n";
        processes.AnswerInTurn(
            request => request.Arguments.Contains("list"),
            new ProcessResult(0, two, string.Empty),
            new ProcessResult(0, one, string.Empty));

        int pruned = await Git.PruneWorktreesAsync(Repository, CancellationToken.None);

        processes.CapturedRequests[1].Arguments.ShouldBe(["worktree", "prune", "--expire", "now"]);
        pruned.ShouldBe(1);
    }

    [Fact]
    public async Task CountChangedAndUntrackedFilesFromPorcelainStatus()
    {
        processes.AnswerAll(new ProcessResult(0, " M src/a.cs\n?? src/b.cs\n M src/c.cs\n", string.Empty));

        int changed = await Git.CountChangedFilesAsync(Worktree, CancellationToken.None);

        Only.ShouldSatisfyAllConditions(
            request => request.WorkingDirectory.ShouldBe(new WorkingFolder.At(Worktree)),
            request => request.Arguments.ShouldBe(["status", "--porcelain"]));
        changed.ShouldBe(3);
    }

    [Fact]
    public async Task CountCommitsNotOnAnyRemoteBranch()
    {
        processes.AnswerAll(new ProcessResult(0, "4\n", string.Empty));

        int unpushed = await Git.CountUnpushedCommitsAsync(Worktree, CancellationToken.None);

        Only.Arguments.ShouldBe(["rev-list", "--count", "HEAD", "--not", "--remotes"]);
        unpushed.ShouldBe(4);
    }

    [Fact]
    public async Task ReadTheLastCommitTimeInIsoFormat()
    {
        processes.AnswerAll(new ProcessResult(0, "2026-10-22T09:27:00+01:00\n", string.Empty));

        DateTimeOffset? lastCommit = await Git.LastCommitAtAsync(Worktree, CancellationToken.None);

        Only.Arguments.ShouldBe(["log", "-1", "--format=%cI"]);
        lastCommit.ShouldBe(new DateTimeOffset(2026, 10, 22, 9, 27, 0, TimeSpan.FromHours(1)));
    }

    [Fact]
    public async Task AnswerTheBranchsCreationFromTheReflog()
    {
        processes.AnswerAll(new ProcessResult(0, "c-status@{1795424000}\tcommit: Show the status line\nc-status@{1795338771}\tbranch: Created from origin/main\n", string.Empty));

        DateTimeOffset? created = await Git.BranchCreatedAtAsync(FolderPath.From(Repository), BranchName.From("c-status"), CancellationToken.None);

        created.ShouldBe(new DateTimeOffset(2026, 11, 22, 9, 12, 51, TimeSpan.Zero));
        created?.Offset.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public async Task AnswerNothingWhenTheOldestEntryIsNotACreation()
    {
        processes.AnswerAll(new ProcessResult(0, "main@{1795338771}\tcommit: Tidy\nmain@{1795000000}\tclone: from https://github.com/northwind/Northwind.Orders.git\n", string.Empty));

        (await Git.BranchCreatedAtAsync(FolderPath.From(Repository), BranchName.From("main"), CancellationToken.None)).ShouldBeNull();
    }

    [Theory]
    [InlineData(0, "")]
    [InlineData(128, "fatal: ambiguous argument 'refs/heads/c-status': unknown revision or path not in the working tree.\n")]
    public async Task AnswerNothingForNoReflogOrAFailure(int exitCode, string error)
    {
        processes.AnswerAll(new ProcessResult(exitCode, string.Empty, error));

        (await Git.BranchCreatedAtAsync(FolderPath.From(Repository), BranchName.From("c-status"), CancellationToken.None)).ShouldBeNull();
    }

    [Theory]
    [InlineData("c-status@{yesterday}\tbranch: Created from origin/main\n")]
    [InlineData("c-status@{1795338771}branch: Created from origin/main\n")]
    [InlineData("c-status\tbranch: Created from origin/main\n")]
    [InlineData("c-status@{99999999999999999999}\tbranch: Created from origin/main\n")]
    public async Task AnswerNothingForAnUnreadableLine(string output)
    {
        processes.AnswerAll(new ProcessResult(0, output, string.Empty));

        (await Git.BranchCreatedAtAsync(FolderPath.From(Repository), BranchName.From("c-status"), CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task AskForTheFullRefName()
    {
        await Git.BranchCreatedAtAsync(FolderPath.From(Repository), BranchName.From("c-status"), CancellationToken.None);

        Only.ShouldSatisfyAllConditions(
            request => request.WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository)),
            request => request.Arguments.ShouldBe(["reflog", "show", "--date=unix", "--format=%gd%x09%gs", "refs/heads/c-status"]));
    }
    [Fact]
    public async Task ReturnNoLastCommitForARepositoryWithoutCommits()
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, "fatal: your current branch 'main' does not have any commits yet"));

        DateTimeOffset? lastCommit = await Git.LastCommitAtAsync(Worktree, CancellationToken.None);

        lastCommit.ShouldBeNull();
    }

    [Theory]
    [InlineData(false, "-d")]
    [InlineData(true, "-D")]
    public async Task DeleteABranchForcingOnlyWhenAsked(bool force, string flag)
    {
        await Git.DeleteBranchAsync(Repository, "fix-123", force, CancellationToken.None);

        Only.Arguments.ShouldBe(["branch", flag, "--", "fix-123"]);
    }

    [Fact]
    public async Task ReadTheDefaultBranchFromOriginsHead()
    {
        processes.AnswerAll(new ProcessResult(0, "origin/main\n", string.Empty));

        string? defaultBranch = await Git.DefaultRemoteBranchAsync(Repository, CancellationToken.None);

        Only.Arguments.ShouldBe(["symbolic-ref", "--short", "refs/remotes/origin/HEAD"]);
        defaultBranch.ShouldBe("origin/main");
    }

    [Fact]
    public async Task ReturnNoDefaultBranchWhenOriginHasNoHead()
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, "fatal: ref refs/remotes/origin/HEAD is not a symbolic ref"));

        string? defaultBranch = await Git.DefaultRemoteBranchAsync(Repository, CancellationToken.None);

        defaultBranch.ShouldBeNull();
    }

    [Theory]
    [InlineData("origin/main", "+refs/heads/main:refs/remotes/origin/main")]
    [InlineData("origin/release/2026", "+refs/heads/release/2026:refs/remotes/origin/release/2026")]
    public async Task FetchOneBranchFromItsRemoteWithoutEverPrompting(string remoteBranch, string refspec)
    {
        await Git.FetchBranchAsync(FolderPath.From(Repository), RemoteBranch.From(remoteBranch), CancellationToken.None);

        Only.ShouldSatisfyAllConditions(
            request => request.WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository)),
            request => request.Arguments.ShouldBe(["fetch", "origin", refspec]),
            request => request.Variables.Count.ShouldBe(3),
            request => request.Variables["GIT_OPTIONAL_LOCKS"].ShouldBe("0"),
            request => request.Variables["GIT_TERMINAL_PROMPT"].ShouldBe("0"),
            request => request.Variables["GCM_INTERACTIVE"].ShouldBe("false"));
    }

    [Fact]
    public async Task PruneOriginWithoutEverPrompting()
    {
        await Git.PruneOriginAsync(FolderPath.From(Repository), CancellationToken.None);

        Only.ShouldSatisfyAllConditions(
            request => request.WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository)),
            request => request.Arguments.ShouldBe(["remote", "prune", "origin"]),
            request => request.Variables.Count.ShouldBe(3),
            request => request.Variables["GIT_OPTIONAL_LOCKS"].ShouldBe("0"),
            request => request.Variables["GIT_TERMINAL_PROMPT"].ShouldBe("0"),
            request => request.Variables["GCM_INTERACTIVE"].ShouldBe("false"));
    }

    [Fact]
    public async Task ThrowGitsWordsWhenAPruneFails()
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, "fatal: could not read Username for 'https://github.com': terminal prompts disabled\n"));

        GitException exception = await Should.ThrowAsync<GitException>(() => Git.PruneOriginAsync(FolderPath.From(Repository), CancellationToken.None));

        exception.Message.ShouldContain("terminal prompts disabled");
    }

    [Fact]
    public async Task ThrowGitsWordsWhenAFetchFails()
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, "fatal: unable to access 'https://github.com/northwind/Northwind.Orders.git/': Could not resolve host: github.com\n"));

        GitException exception = await Should.ThrowAsync<GitException>(() => Git.FetchBranchAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), CancellationToken.None));

        exception.Message.ShouldContain("Could not resolve host: github.com");
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(128, false)]
    public async Task AnswerWhetherALocalBranchExists(int exitCode, bool expected)
    {
        processes.AnswerAll(new ProcessResult(exitCode, string.Empty, string.Empty));

        bool exists = await Git.BranchExistsAsync(FolderPath.From(Repository), BranchName.From("main"), CancellationToken.None);

        Only.ShouldSatisfyAllConditions(
            request => request.WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository)),
            request => request.Arguments.ShouldBe(["rev-parse", "--verify", "--quiet", "refs/heads/main"]));
        exists.ShouldBe(expected);
    }

    [Fact]
    public async Task FastForwardTheCheckedOutBranchOnly()
    {
        await Git.FastForwardCheckoutAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), CancellationToken.None);

        Only.ShouldSatisfyAllConditions(
            request => request.WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository)),
            request => request.Arguments.ShouldBe(["merge", "--ff-only", "refs/remotes/origin/main"]));
    }

    [Fact]
    public async Task FastForwardABranchThatIsNotCheckedOutWithoutAForce()
    {
        await Git.FastForwardBranchAsync(FolderPath.From(Repository), BranchName.From("main"), RemoteBranch.From("origin/main"), CancellationToken.None);

        Only.ShouldSatisfyAllConditions(
            request => request.WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository)),
            request => request.Arguments.ShouldBe(["fetch", ".", "refs/remotes/origin/main:refs/heads/main"]));
    }

    [Fact]
    public async Task ThrowGitsWordsWhenAFastForwardIsRefused()
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, "fatal: Not possible to fast-forward, aborting.\n"));

        GitException checkout = await Should.ThrowAsync<GitException>(() => Git.FastForwardCheckoutAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), CancellationToken.None));
        GitException branch = await Should.ThrowAsync<GitException>(() => Git.FastForwardBranchAsync(FolderPath.From(Repository), BranchName.From("main"), RemoteBranch.From("origin/main"), CancellationToken.None));

        checkout.Message.ShouldContain("Not possible to fast-forward");
        branch.Message.ShouldContain("Not possible to fast-forward");
    }

    private static bool AsksForTheEmail(ProcessRequest request) => request.Arguments.SequenceEqual(["config", "--get", "user.email"]);

    [Fact]
    public async Task ReadTheEmailOncePerRepositoryForTenMinutes()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 11, 29, 9, 0, 0, TimeSpan.Zero));
        GitCli git = new(processes, "git", clock);
        FolderPath other = FolderPath.From(@"C:\repos\Northwind.Billing");

        await git.ListBranchesAsync(FolderPath.From(Repository), CancellationToken.None);
        clock.Advance(TimeSpan.FromMinutes(9));
        await git.ListBranchesAsync(FolderPath.From(Repository), CancellationToken.None);
        await git.ListBranchesAsync(other, CancellationToken.None);

        processes.CapturedRequests.Count(AsksForTheEmail).ShouldBe(2);
        processes.CapturedRequests.Where(AsksForTheEmail).Select(request => request.WorkingDirectory).ShouldBe([new WorkingFolder.At(Repository), new WorkingFolder.At(other.Value)]);
    }

    [Fact]
    public async Task ReadTheEmailAgainAfterTenMinutes()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 11, 29, 9, 0, 0, TimeSpan.Zero));
        GitCli git = new(processes, "git", clock);

        await git.ListBranchesAsync(FolderPath.From(Repository), CancellationToken.None);
        clock.Advance(TimeSpan.FromMinutes(10));
        await git.ListBranchesAsync(FolderPath.From(Repository), CancellationToken.None);

        processes.CapturedRequests.Count(AsksForTheEmail).ShouldBe(2);
    }

    [Fact]
    public async Task JudgeBranchesByTheEmailItKeptUntilItReadsItAgain()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 11, 29, 9, 0, 0, TimeSpan.Zero));
        GitCli git = new(processes, "git", clock);
        processes.Answer(request => request.Arguments[0] == "for-each-ref", new ProcessResult(0, "refs/remotes/origin/fix-123\0\0\02026-11-29T08:00:00+00:00\0<me@northwind.test>\0\n", string.Empty));
        processes.Answer(AsksForTheEmail, new ProcessResult(0, "me@northwind.test\n", string.Empty));

        (await git.ListBranchesAsync(FolderPath.From(Repository), CancellationToken.None)).Single().Mine.ShouldBeTrue();

        processes.Answer(AsksForTheEmail, new ProcessResult(0, "someone@northwind.test\n", string.Empty));
        clock.Advance(TimeSpan.FromMinutes(9));
        (await git.ListBranchesAsync(FolderPath.From(Repository), CancellationToken.None)).Single().Mine.ShouldBeTrue();

        clock.Advance(TimeSpan.FromMinutes(1));
        (await git.ListBranchesAsync(FolderPath.From(Repository), CancellationToken.None)).Single().Mine.ShouldBeFalse();
    }

    [Fact]
    public async Task NotKeepAFailedEmailRead()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 11, 29, 9, 0, 0, TimeSpan.Zero));
        GitCli git = new(processes, "git", clock);
        processes.Answer(AsksForTheEmail, new ProcessResult(1, string.Empty, string.Empty));

        await git.ListBranchesAsync(FolderPath.From(Repository), CancellationToken.None);
        await git.ListBranchesAsync(FolderPath.From(Repository), CancellationToken.None);

        processes.CapturedRequests.Count(AsksForTheEmail).ShouldBe(2);
    }

    [Fact]
    public async Task TurnOptionalLocksOffForEveryRun()
    {
        await Git.ListWorktreesAsync(Repository, CancellationToken.None);
        await Git.CountChangedFilesAsync(Worktree, CancellationToken.None);
        await Git.CurrentBranchAsync(Worktree, CancellationToken.None);

        processes.CapturedRequests.Count.ShouldBe(3);
        processes.CapturedRequests.ShouldAllBe(request => request.Variables.Count == 1 && request.Variables["GIT_OPTIONAL_LOCKS"] == "0");
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public async Task DecideMergedByWhetherTheBranchIsAnAncestor(int exitCode, bool expected)
    {
        processes.AnswerAll(new ProcessResult(exitCode, string.Empty, string.Empty));

        bool merged = await Git.IsMergedAsync(Repository, "fix-123", "origin/main", CancellationToken.None);

        Only.Arguments.ShouldBe(["merge-base", "--is-ancestor", "fix-123", "origin/main"]);
        merged.ShouldBe(expected);
    }

    [Fact]
    public async Task ReportNoCurrentBranchWhenDetached()
    {
        processes.AnswerAll(new ProcessResult(0, "\n", string.Empty));

        string? branch = await Git.CurrentBranchAsync(Worktree, CancellationToken.None);

        Only.Arguments.ShouldBe(["branch", "--show-current"]);
        branch.ShouldBeNull();
    }

    [Fact]
    public async Task ReportNoRepositoryRootOutsideARepository()
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, "fatal: not a git repository"));

        string? root = await Git.RepositoryRootAsync(@"C:\temp", CancellationToken.None);

        Only.Arguments.ShouldBe(["rev-parse", "--show-toplevel"]);
        root.ShouldBeNull();
    }

    [Fact]
    public async Task ReportTheRepositoryRootAsAWindowsPath()
    {
        processes.AnswerAll(new ProcessResult(0, "C:/repos/Northwind.Orders\n", string.Empty));

        string? root = await Git.RepositoryRootAsync(@"C:\repos\Northwind.Orders\src", CancellationToken.None);

        root.ShouldBe(@"C:\repos\Northwind.Orders");
    }

    [Fact]
    public async Task ListIgnoredFilesFromNulSeparatedOutput()
    {
        processes.AnswerAll(new ProcessResult(0, "src/appsettings.local.json\0secrets/key file.txt\0Café.local.json\0", string.Empty));

        IReadOnlyList<string> ignored = await Git.ListIgnoredFilesAsync(Repository, CancellationToken.None);

        Only.Arguments.ShouldBe(["ls-files", "--others", "--ignored", "--exclude-standard", "-z"]);
        ignored.ShouldBe(["src/appsettings.local.json", "secrets/key file.txt", "Café.local.json"]);
    }

    [Fact]
    public async Task FindTheMainCheckoutOfALinkedWorktreeFromTheCommonDir()
    {
        processes.AnswerAll(new ProcessResult(0, "C:/repos/Northwind.Orders/.git\n", string.Empty));

        string? main = await Git.MainCheckoutOfAsync(Worktree, CancellationToken.None);

        Only.Arguments.ShouldBe(["rev-parse", "--path-format=absolute", "--git-common-dir"]);
        main.ShouldBe(@"C:\repos\Northwind.Orders");
    }

    [Fact]
    public async Task LocateAFolderWithOneRevParseAskingForBothAnswers()
    {
        processes.AnswerAll(new ProcessResult(0, "C:/repos/Northwind.Orders-fix-123\nC:/repos/Northwind.Orders/.git\n", string.Empty));

        GitLocation? location = await Git.LocateAsync(Worktree, CancellationToken.None);

        Only.Arguments.ShouldBe(["rev-parse", "--path-format=absolute", "--show-toplevel", "--git-common-dir"]);
        location.ShouldBe(new GitLocation(@"C:\repos\Northwind.Orders-fix-123", @"C:\repos\Northwind.Orders"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("C:/repos/Northwind.Orders-fix-123\n")]
    public async Task AnswerNoLocationWhenRevParseFailsOrAnswersOnlyOneLine(string output)
    {
        processes.AnswerAll(new ProcessResult(output.Length == 0 ? 128 : 0, output, string.Empty));

        (await Git.LocateAsync(Worktree, CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task AnswerTheOriginUrl()
    {
        processes.AnswerAll(new ProcessResult(0, "https://github.com/northwind/Northwind.Orders.git\n", string.Empty));

        string? url = await Git.OriginUrlAsync(Repository, CancellationToken.None);

        Only.ShouldSatisfyAllConditions(
            request => request.WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository)),
            request => request.Arguments.ShouldBe(["remote", "get-url", "origin"]));
        url.ShouldBe("https://github.com/northwind/Northwind.Orders.git");
    }

    [Fact]
    public async Task AnswerNullWithoutAnOrigin()
    {
        processes.AnswerAll(new ProcessResult(2, string.Empty, "error: No such remote 'origin'"));

        (await Git.OriginUrlAsync(Repository, CancellationToken.None)).ShouldBeNull();
    }
}