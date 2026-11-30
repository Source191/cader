using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>The commits a branch has after a pull request's head, or on no remote, against the real git.</summary>
[Trait("Category", "Integration")]
public sealed class GitCliCommitCountsShould : GitCliTests
{
    [Fact]
    public async Task CountTheCommitsABranchHasAfterAPullRequestsHead()
    {
        await CloneABareOriginAsync();
        await RunGitAsync("switch", "-q", "-c", "fix-88");
        await CommitInAsync(Repository, "Fix.cs", "class Fix;");
        CommitId head = CommitId.From(await OutputOfGitAsync(Repository, "rev-parse", "HEAD"));
        FolderPath repository = FolderPath.From(Repository);

        (await Git.CountCommitsAfterAsync(repository, "refs/heads/fix-88", head, TestContext.Current.CancellationToken)).ShouldBe(0);

        await CommitInAsync(Repository, "After.cs", "class After;");
        await RunGitAsync("switch", "-q", "main");
        await RunGitAsync("update-ref", "refs/heads/-x", "refs/heads/fix-88");

        (await Git.CountCommitsAfterAsync(repository, "refs/heads/fix-88", head, TestContext.Current.CancellationToken)).ShouldBe(1);
        (await Git.CountCommitsAfterAsync(repository, "refs/heads/-x", head, TestContext.Current.CancellationToken)).ShouldBe(1);
        (await Git.CountCommitsAfterAsync(repository, "refs/remotes/origin/main", head, TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task CountNoCommitsRebasedOntoMainBeforeTheMerge()
    {
        await CloneABareOriginAsync();
        await RunGitAsync("switch", "-q", "-c", "fix-90");
        await CommitInAsync(Repository, "Refund.cs", "class Refund;");
        await CommitInAsync(Repository, "Retry.cs", "class Retry;");
        await PushFromElsewhereAsync("Tax.cs", "class Tax;");
        await RunGitAsync("switch", "-q", "main");
        await RunGitAsync("pull", "-q", "--ff-only");
        await RunGitAsync("cherry-pick", "main..fix-90");
        await RunGitAsync("push", "-q", "origin", "main");
        CommitId mergedHead = CommitId.From(await OutputOfGitAsync(Repository, "rev-parse", "HEAD"));

        int? count = await Git.CountCommitsAfterAsync(FolderPath.From(Repository), "refs/heads/fix-90", mergedHead, TestContext.Current.CancellationToken);

        count.ShouldBe(0);
    }

    [Fact]
    public async Task CountNoCommitsOfABranchMovedForwardToMainAfterItsMerge()
    {
        await CloneABareOriginAsync();
        await RunGitAsync("switch", "-q", "-c", "fix-91");
        await CommitInAsync(Repository, "Refund.cs", "class Refund;");
        CommitId mergedHead = CommitId.From(await OutputOfGitAsync(Repository, "rev-parse", "HEAD"));
        await RunGitAsync("switch", "-q", "main");
        await RunGitAsync("merge", "-q", "--ff-only", "fix-91");
        await CommitInAsync(Repository, "Tax.cs", "class Tax;");
        await RunGitAsync("push", "-q", "origin", "main");
        await RunGitAsync("branch", "-f", "fix-91", "origin/main");

        int? count = await Git.CountCommitsAfterAsync(FolderPath.From(Repository), "refs/heads/fix-91", mergedHead, TestContext.Current.CancellationToken);

        count.ShouldBe(0);
    }

    [Fact]
    public async Task CountOnlyTheWorkAfterTheMergeThatMainLacks()
    {
        CommitId mergedHead = await BranchWithMainMergedInAndOneCommitAfterItsHeadAsync();

        int? count = await Git.CountCommitsAfterAsync(FolderPath.From(Repository), "refs/heads/fix-92", mergedHead, TestContext.Current.CancellationToken);

        count.ShouldBe(1);
    }

    [Fact]
    public async Task CountEveryCommitAfterTheHeadWhenOriginsDefaultIsNotRecorded()
    {
        CommitId mergedHead = await BranchWithMainMergedInAndOneCommitAfterItsHeadAsync();
        await RunGitAsync("remote", "set-head", "origin", "-d");

        int? count = await Git.CountCommitsAfterAsync(FolderPath.From(Repository), "refs/heads/fix-92", mergedHead, TestContext.Current.CancellationToken);

        count.ShouldBe(3);
    }

    [Fact]
    public async Task AnswerNoCountForAHeadGitHasNotGotOrARevisionThatIsNotARef()
    {
        await CloneABareOriginAsync();
        FolderPath repository = FolderPath.From(Repository);
        CommitId head = CommitId.From(await OutputOfGitAsync(Repository, "rev-parse", "HEAD"));
        CommitId unknown = CommitId.From("0123456789abcdef0123456789abcdef01234567");

        (await Git.CountCommitsAfterAsync(repository, "refs/heads/main", unknown, TestContext.Current.CancellationToken)).ShouldBeNull();
        (await Git.CountCommitsAfterAsync(repository, "main", head, TestContext.Current.CancellationToken)).ShouldBeNull();
        (await Git.CountCommitsAfterAsync(repository, "--all", head, TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    [Fact]
    public async Task CountTheCommitsOfABranchCheckedOutNowhereThatAreOnNoRemote()
    {
        await CloneABareOriginAsync();
        await RunGitAsync("switch", "-q", "-c", "spike-refunds");
        await CommitInAsync(Repository, "Refunds.cs", "class Refunds;");
        await CommitInAsync(Repository, "Retry.cs", "class Retry;");
        await RunGitAsync("switch", "-q", "main");
        await RunGitAsync("update-ref", "refs/heads/-x", "refs/heads/spike-refunds");
        FolderPath repository = FolderPath.From(Repository);

        (await Git.CountCommitsOnNoRemoteAsync(repository, BranchName.From("spike-refunds"), TestContext.Current.CancellationToken)).ShouldBe(2);
        (await Git.CountCommitsOnNoRemoteAsync(repository, BranchName.From("-x"), TestContext.Current.CancellationToken)).ShouldBe(2);
        (await Git.CountCommitsOnNoRemoteAsync(repository, BranchName.From("main"), TestContext.Current.CancellationToken)).ShouldBe(0);
        await Should.ThrowAsync<GitException>(() => Git.CountCommitsOnNoRemoteAsync(repository, BranchName.From("no-such-branch"), TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// fix-92 with one commit at its merged head, then main's newer commit merged into it and one more commit of its own:
    /// three commits after the head, of which only the last is work main lacks. Answers the merged head.
    /// </summary>
    private async Task<CommitId> BranchWithMainMergedInAndOneCommitAfterItsHeadAsync()
    {
        await CloneABareOriginAsync();
        await RunGitAsync("switch", "-q", "-c", "fix-92");
        await CommitInAsync(Repository, "Refund.cs", "class Refund;");
        CommitId mergedHead = CommitId.From(await OutputOfGitAsync(Repository, "rev-parse", "HEAD"));
        await PushFromElsewhereAsync("Tax.cs", "class Tax;");
        await RunGitAsync("fetch", "-q");
        await RunGitAsync("merge", "-q", "--no-edit", "origin/main");
        await CommitInAsync(Repository, "Retry.cs", "class Retry;");

        return mergedHead;
    }
}