using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>Listing, pruning, dating and deleting branches, against the real git.</summary>
[Trait("Category", "Integration")]
public sealed class GitCliBranchesShould : GitCliTests
{
    [Fact]
    public async Task SayWhetherALocalBranchExists()
    {
        await CloneABareOriginAsync();

        (await Git.BranchExistsAsync(FolderPath.From(Repository), BranchName.From("main"), TestContext.Current.CancellationToken)).ShouldBeTrue();
        (await Git.BranchExistsAsync(FolderPath.From(Repository), BranchName.From("release"), TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public async Task ReadOriginsDefaultBranchFromAClone()
    {
        await CloneABareOriginAsync();

        (await Git.DefaultRemoteBranchAsync(Repository, TestContext.Current.CancellationToken)).ShouldBe("origin/main");
    }

    [Fact]
    public async Task ListEveryLocalBranchWithItsUpstreamAndEachBranchOnlyOnOrigin()
    {
        await CloneABareOriginAsync();
        await RunGitAsync("switch", "-q", "-c", "tracked");
        await CommitInAsync(Repository, "Tracked.cs", "class Tracked;");
        await RunGitAsync("push", "-q", "-u", "origin", "tracked");
        await RunGitAsync("switch", "-q", "-c", "gone");
        await RunGitAsync("push", "-q", "-u", "origin", "gone");
        await RunGitAsync("push", "-q", "origin", "--delete", "gone");
        await RunGitAsync("switch", "-q", "-c", "unpushed");
        await CommitInAsync(Repository, "Unpushed.cs", "class Unpushed;");
        await RunGitAsync("switch", "-q", "main");
        await RunGitAsync("update-ref", "refs/heads/-x", "HEAD");
        await PushABranchFromElsewhereAsync("c-new-bug", "TESTS@example.test");
        await PushABranchFromElsewhereAsync("dependabot-bump", "bot@example.test");
        await RunGitAsync("fetch", "-q", "--prune");

        IReadOnlyList<GitBranch> branches = await Git.ListBranchesAsync(FolderPath.From(Repository), TestContext.Current.CancellationToken);

        branches.ShouldAllBe(branch => branch.TipAt > DateTimeOffset.UnixEpoch);
        branches.Select(branch => branch with { TipAt = DateTimeOffset.UnixEpoch }).ShouldBe(
        [
            Local("-x", new Upstream.None()),
            Local("gone", new Upstream.Gone()),
            Local("main", new Upstream.Tracking(RemoteBranch.From("origin/main"))),
            Local("tracked", new Upstream.Tracking(RemoteBranch.From("origin/tracked"))),
            Local("unpushed", new Upstream.None()),
            new GitBranch.OriginOnly(BranchName.From("c-new-bug"), DateTimeOffset.UnixEpoch, Mine: true),
            new GitBranch.OriginOnly(BranchName.From("dependabot-bump"), DateTimeOffset.UnixEpoch, Mine: false),
        ],
        ignoreOrder: true);
    }

    [Fact]
    public async Task PruneOnlyTheBranchesOriginHasDeleted()
    {
        await CloneABareOriginAsync();
        await PushABranchFromElsewhereAsync("kept", "me@example.test");
        await PushABranchFromElsewhereAsync("old-fix", "me@example.test");
        await RunGitAsync("fetch", "-q");
        await RunGitAsync("branch", "-q", "spike", "main");
        await OutputOfGitAsync(Elsewhere, "push", "-q", "origin", "--delete", "old-fix");
        FolderPath repository = FolderPath.From(Repository);
        IReadOnlyList<GitBranch> before = await Git.ListBranchesAsync(repository, TestContext.Current.CancellationToken);

        await Git.PruneOriginAsync(repository, TestContext.Current.CancellationToken);

        IReadOnlyList<GitBranch> after = await Git.ListBranchesAsync(repository, TestContext.Current.CancellationToken);
        before.OfType<GitBranch.OriginOnly>().Select(branch => branch.Name.Value).ShouldBe(["kept", "old-fix"], ignoreOrder: true);
        after.OfType<GitBranch.OriginOnly>().Select(branch => branch.Name.Value).ShouldBe(["kept"]);
        after.OfType<GitBranch.Local>().ShouldBe(before.OfType<GitBranch.Local>(), ignoreOrder: true);
    }

    [Fact]
    public async Task ReadAnUpstreamThatIsALocalBranchAsNoneEvenOnceItIsDeleted()
    {
        await CloneABareOriginAsync();
        await RunGitAsync("branch", "-q", "feature/x", "main");
        await RunGitAsync("branch", "-q", "local-up", "main");
        await RunGitAsync("branch", "-q", "--set-upstream-to=feature/x", "local-up");
        FolderPath repository = FolderPath.From(Repository);

        (await Git.ListBranchesAsync(repository, TestContext.Current.CancellationToken)).OfType<GitBranch.Local>().Single(branch => branch.Name == BranchName.From("local-up")).Upstream.ShouldBe(new Upstream.None());

        await RunGitAsync("branch", "-q", "-D", "feature/x");

        (await Git.ListBranchesAsync(repository, TestContext.Current.CancellationToken)).OfType<GitBranch.Local>().Single(branch => branch.Name == BranchName.From("local-up")).Upstream.ShouldBe(new Upstream.None());
    }

    [Fact]
    public async Task DeleteABranchWhoseNameStartsWithAHyphen()
    {
        await CreateRepositoryWithOneCommitAsync();
        await RunGitAsync("update-ref", "refs/heads/-x", "HEAD");

        await Git.DeleteBranchAsync(Repository, "-x", force: true, TestContext.Current.CancellationToken);

        (await Git.BranchExistsAsync(FolderPath.From(Repository), BranchName.From("-x"), TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public async Task ReadWhenABranchWasCreated()
    {
        DateTimeOffset began = TimeProvider.System.GetUtcNow().AddSeconds(-5);
        await CreateRepositoryWithOneCommitAsync();
        await RunGitAsync("branch", "tidy-logging");
        await Git.AddWorktreeAsync(Repository, Worktree, "fix-123", "main", TestContext.Current.CancellationToken);
        await RunGitAsync("branch", "spike-cache");
        await RunGitAsync("branch", "-m", "spike-cache", "refund-retry");
        DateTimeOffset ended = TimeProvider.System.GetUtcNow().AddSeconds(5);
        FolderPath repository = FolderPath.From(Repository);

        foreach (string created in new[] { "tidy-logging", "fix-123", "refund-retry" })
        {
            DateTimeOffset? at = await Git.BranchCreatedAtAsync(repository, BranchName.From(created), TestContext.Current.CancellationToken);
            at.ShouldNotBeNull(created);
            at.Value.ShouldBeInRange(began, ended);
        }

        (await Git.BranchCreatedAtAsync(repository, BranchName.From("main"), TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    /// <summary>Pushes a new branch to origin from the other checkout, its one commit authored with the email given.</summary>
    private async Task PushABranchFromElsewhereAsync(string branch, string email)
    {
        await OutputOfGitAsync(Elsewhere, "switch", "-q", "-c", branch, "main");
        await File.WriteAllTextAsync(Path.Combine(Elsewhere, $"{branch}.txt"), branch, TestContext.Current.CancellationToken);
        await OutputOfGitAsync(Elsewhere, "add", "-A");
        await OutputOfGitAsync(Elsewhere, "-c", $"user.email={email}", "commit", "-q", "-m", $"Add {branch}");
        await OutputOfGitAsync(Elsewhere, "push", "-q", "origin", branch);
    }

    private static GitBranch.Local Local(string branch, Upstream upstream) => new(BranchName.From(branch), upstream, DateTimeOffset.UnixEpoch, Mine: true);
}