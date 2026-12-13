using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>Listing, adding, removing and pruning worktrees, and what git answers about a repository, against the real git.</summary>
[Trait("Category", "Integration")]
public sealed class GitCliWorktreesShould : GitCliTests
{
    [Fact]
    public async Task ListOnlyTheMainCheckoutOfAFreshRepository()
    {
        await CreateRepositoryWithOneCommitAsync();

        IReadOnlyList<GitWorktreeEntry> entries = await Git.ListWorktreesAsync(Repository, TestContext.Current.CancellationToken);

        entries.Single().ShouldSatisfyAllConditions(
            entry => entry.IsMain.ShouldBeTrue(),
            entry => entry.Head.ShouldBe(new Head.OnBranch(BranchName.From("main"))),
            entry => entry.Path.ShouldBe(Repository, StringCompareShould.IgnoreCase));
    }

    [Fact]
    public async Task AddListInspectAndRemoveASiblingWorktree()
    {
        await CreateRepositoryWithOneCommitAsync();

        await Git.AddWorktreeAsync(Repository, Worktree, "fix-123", "main", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(Worktree, "new.txt"), "untracked", TestContext.Current.CancellationToken);

        IReadOnlyList<GitWorktreeEntry> entries = await Git.ListWorktreesAsync(Repository, TestContext.Current.CancellationToken);
        entries.Count.ShouldBe(2);
        entries[1].Head.ShouldBe(new Head.OnBranch(BranchName.From("fix-123")));
        (await Git.CountChangedFilesAsync(Worktree, TestContext.Current.CancellationToken)).ShouldBe(1);
        (await Git.CountUnpushedCommitsAsync(Worktree, TestContext.Current.CancellationToken)).ShouldBe(1);
        (await Git.LastCommitAtAsync(Worktree, TestContext.Current.CancellationToken)).ShouldNotBeNull();
        (await Git.CurrentBranchAsync(Worktree, TestContext.Current.CancellationToken)).ShouldBe("fix-123");
        (await Git.LocateAsync(Worktree, TestContext.Current.CancellationToken)).ShouldBeOfType<GitLocationRead.Located>().Location.MainCheckout.ShouldBe(Repository, StringCompareShould.IgnoreCase);
        (await Git.IsMergedAsync(Repository, "fix-123", "main", TestContext.Current.CancellationToken)).ShouldBeTrue();

        await Git.RemoveWorktreeAsync(Repository, Worktree, force: true, TestContext.Current.CancellationToken);
        await Git.DeleteBranchAsync(Repository, "fix-123", force: false, TestContext.Current.CancellationToken);

        Directory.Exists(Worktree).ShouldBeFalse();
        (await Git.ListWorktreesAsync(Repository, TestContext.Current.CancellationToken)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task LocateATopLevelAndItsCommonDirectoryInOneRun()
    {
        await CreateRepositoryWithOneCommitAsync();
        await Git.AddWorktreeAsync(Repository, Worktree, "fix-123", "main", TestContext.Current.CancellationToken);
        Directory.CreateDirectory(Path.Combine(Worktree, "src"));

        GitLocation linked = (await Git.LocateAsync(Path.Combine(Worktree, "src"), TestContext.Current.CancellationToken)).ShouldBeOfType<GitLocationRead.Located>().Location;
        GitLocation main = (await Git.LocateAsync(Repository, TestContext.Current.CancellationToken)).ShouldBeOfType<GitLocationRead.Located>().Location;

        linked.Root.ShouldBe(Worktree, StringCompareShould.IgnoreCase);
        linked.MainCheckout.ShouldBe(Repository, StringCompareShould.IgnoreCase);
        main.Root.ShouldBe(Repository, StringCompareShould.IgnoreCase);
        main.MainCheckout.ShouldBe(Repository, StringCompareShould.IgnoreCase);
    }

    [Fact]
    public async Task LocateTheCheckoutOfASubmodule()
    {
        await CreateRepositoryWithOneCommitAsync();
        string shared = Path.Combine(Root, "Northwind.Shared");
        Directory.CreateDirectory(shared);
        await OutputOfGitAsync(shared, "init", "-q", "-b", "main");
        await IdentifyAsync(shared);
        await CommitInAsync(shared, "readme.md", "shared");
        await RunGitAsync("-c", "protocol.file.allow=always", "submodule", "add", "-q", shared, "shared");
        string submodule = Path.Combine(Repository, "shared");

        GitLocation located = (await Git.LocateAsync(submodule, TestContext.Current.CancellationToken)).ShouldBeOfType<GitLocationRead.Located>().Location;

        located.Root.ShouldBe(submodule, StringCompareShould.IgnoreCase);
        located.MainCheckout.ShouldBe(submodule, StringCompareShould.IgnoreCase);
    }

    [Fact]
    public async Task AnswerNotARepositoryOutsideARepository()
    {
        Directory.CreateDirectory(Root);

        (await Git.LocateAsync(Root, TestContext.Current.CancellationToken)).ShouldBe(new GitLocationRead.NotARepository());
    }

    [Fact]
    public async Task PruneARegistrationWhoseFolderWasDeletedByHand()
    {
        await CreateRepositoryWithOneCommitAsync();
        await Git.AddWorktreeAsync(Repository, Worktree, "fix-123", "main", TestContext.Current.CancellationToken);
        Directory.Delete(Worktree, recursive: true);

        int pruned = await Git.PruneWorktreesAsync(Repository, TestContext.Current.CancellationToken);

        pruned.ShouldBe(1);
        (await Git.ListWorktreesAsync(Repository, TestContext.Current.CancellationToken)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task AnswerTheOriginUrlOnlyOnceARemoteIsAdded()
    {
        await CreateRepositoryWithOneCommitAsync();

        (await Git.OriginUrlAsync(Repository, TestContext.Current.CancellationToken)).ShouldBeNull();
        await RunGitAsync("remote", "add", "origin", "https://github.com/northwind/Northwind.Orders.git");
        (await Git.OriginUrlAsync(Repository, TestContext.Current.CancellationToken)).ShouldBe("https://github.com/northwind/Northwind.Orders.git");
    }

    [Fact]
    public async Task AnswerRepositoryQuestionsOutsideAndInsideARepository()
    {
        await CreateRepositoryWithOneCommitAsync();
        string nested = Path.Combine(Repository, "src");
        Directory.CreateDirectory(nested);

        (await Git.LocateAsync(nested, TestContext.Current.CancellationToken)).ShouldBeOfType<GitLocationRead.Located>().Location.Root.ShouldBe(Repository, StringCompareShould.IgnoreCase);
        (await Git.LocateAsync(Root, TestContext.Current.CancellationToken)).ShouldBe(new GitLocationRead.NotARepository());
        (await Git.DefaultRemoteBranchAsync(Repository, TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    [Fact]
    public async Task AddAWorktreeUnderAFolderThatDoesNotExistYet()
    {
        await CreateRepositoryWithOneCommitAsync();
        string worktree = Path.Combine(Root, "worktrees", "Northwind.Orders-fix-123");

        await Git.AddWorktreeAsync(Repository, worktree, "fix-123", "main", TestContext.Current.CancellationToken);

        File.Exists(Path.Combine(worktree, "README.md")).ShouldBeTrue("git creates the missing worktree root");
    }
}