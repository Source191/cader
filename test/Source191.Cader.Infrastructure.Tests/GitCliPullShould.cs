using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>Fetching, and moving main forward to what was fetched, against the real git.</summary>
[Trait("Category", "Integration")]
public sealed class GitCliPullShould : GitCliTests
{
    [Fact]
    public async Task FetchOriginsNewCommitIntoTheRemoteTrackingBranch()
    {
        await CloneABareOriginAsync();
        string before = await OutputOfGitAsync(Repository, "rev-parse", "refs/remotes/origin/main");
        string pushed = await PushFromElsewhereAsync("Orders.cs", "class Orders;");

        await Git.FetchBranchAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken);

        (await OutputOfGitAsync(Repository, "rev-parse", "refs/remotes/origin/main")).ShouldBe(pushed);
        pushed.ShouldNotBe(before);
        (await OutputOfGitAsync(Repository, "rev-parse", "refs/heads/main")).ShouldBe(before, "a fetch moves no local branch");
    }

    [Fact]
    public async Task FastForwardTheCheckedOutMainAndKeepAChangeTheCommitsDoNotTouch()
    {
        await CloneABareOriginAsync();
        string pushed = await PushFromElsewhereAsync("Orders.cs", "class Orders;");
        await File.WriteAllTextAsync(Path.Combine(Repository, "README.md"), "# changed here", TestContext.Current.CancellationToken);
        await Git.FetchBranchAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken);

        await Git.FastForwardCheckoutAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken);

        (await OutputOfGitAsync(Repository, "rev-parse", "HEAD")).ShouldBe(pushed);
        (await File.ReadAllTextAsync(Path.Combine(Repository, "Orders.cs"), TestContext.Current.CancellationToken)).ShouldBe("class Orders;");
        (await File.ReadAllTextAsync(Path.Combine(Repository, "README.md"), TestContext.Current.CancellationToken)).ShouldBe("# changed here");
    }

    [Fact]
    public async Task RefuseToFastForwardOverAChangeTheCommitsTouch()
    {
        await CloneABareOriginAsync();
        string before = await OutputOfGitAsync(Repository, "rev-parse", "HEAD");
        await PushFromElsewhereAsync("README.md", "# changed on origin");
        await File.WriteAllTextAsync(Path.Combine(Repository, "README.md"), "# changed here", TestContext.Current.CancellationToken);
        await Git.FetchBranchAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken);

        await Should.ThrowAsync<GitException>(() => Git.FastForwardCheckoutAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken));

        (await OutputOfGitAsync(Repository, "rev-parse", "HEAD")).ShouldBe(before);
        (await File.ReadAllTextAsync(Path.Combine(Repository, "README.md"), TestContext.Current.CancellationToken)).ShouldBe("# changed here");
    }

    [Fact]
    public async Task RefuseToFastForwardAMainWithACommitOfItsOwn()
    {
        await CloneABareOriginAsync();
        await CommitInAsync(Repository, "Local.cs", "class Local;");
        string local = await OutputOfGitAsync(Repository, "rev-parse", "HEAD");
        await PushFromElsewhereAsync("Orders.cs", "class Orders;");
        await Git.FetchBranchAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken);

        await Should.ThrowAsync<GitException>(() => Git.FastForwardCheckoutAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken));

        (await OutputOfGitAsync(Repository, "rev-parse", "HEAD")).ShouldBe(local);
    }

    [Fact]
    public async Task MoveAMainThatIsNotCheckedOutAndLeaveTheCheckoutAlone()
    {
        await CloneABareOriginAsync();
        await RunGitAsync("switch", "-q", "-c", "fix-99");
        string pushed = await PushFromElsewhereAsync("Orders.cs", "class Orders;");
        await Git.FetchBranchAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken);

        await Git.FastForwardBranchAsync(FolderPath.From(Repository), BranchName.From("main"), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken);

        (await OutputOfGitAsync(Repository, "rev-parse", "refs/heads/main")).ShouldBe(pushed);
        (await Git.CurrentBranchAsync(Repository, TestContext.Current.CancellationToken)).ShouldBe("fix-99");
        File.Exists(Path.Combine(Repository, "Orders.cs")).ShouldBeFalse("no worktree's files change");
    }

    [Fact]
    public async Task RefuseToMoveABranchThatIsNotAFastForwardOrIsCheckedOut()
    {
        await CloneABareOriginAsync();
        await PushFromElsewhereAsync("Orders.cs", "class Orders;");
        await Git.FetchBranchAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken);

        await Should.ThrowAsync<GitException>(() => Git.FastForwardBranchAsync(FolderPath.From(Repository), BranchName.From("main"), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken));

        await CommitInAsync(Repository, "Local.cs", "class Local;");
        string local = await OutputOfGitAsync(Repository, "rev-parse", "HEAD");
        await RunGitAsync("switch", "-q", "-c", "fix-99");
        await Should.ThrowAsync<GitException>(() => Git.FastForwardBranchAsync(FolderPath.From(Repository), BranchName.From("main"), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken));
        (await OutputOfGitAsync(Repository, "rev-parse", "refs/heads/main")).ShouldBe(local);
    }

    /// <summary>
    /// A main ahead of origin's, with nothing new on origin: merge --ff-only answers "Already up to date" in the checkout,
    /// while fetch . refuses to move a branch elsewhere backwards, so Pull warns only when main is not checked out.
    /// </summary>
    [Fact]
    public async Task LeaveAMainAheadOfOriginWhereItIsEitherWay()
    {
        await CloneABareOriginAsync();
        await CommitInAsync(Repository, "Local.cs", "class Local;");
        string local = await OutputOfGitAsync(Repository, "rev-parse", "HEAD");
        await Git.FetchBranchAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken);

        await Git.FastForwardCheckoutAsync(FolderPath.From(Repository), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken);
        (await OutputOfGitAsync(Repository, "rev-parse", "HEAD")).ShouldBe(local);

        await RunGitAsync("switch", "-q", "-c", "fix-99");
        await Should.ThrowAsync<GitException>(() => Git.FastForwardBranchAsync(FolderPath.From(Repository), BranchName.From("main"), RemoteBranch.From("origin/main"), TestContext.Current.CancellationToken));
        (await OutputOfGitAsync(Repository, "rev-parse", "refs/heads/main")).ShouldBe(local);
    }
}