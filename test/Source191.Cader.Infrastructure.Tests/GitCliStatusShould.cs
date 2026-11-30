using Source191.Cader.Ports;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>A checkout's changed files and unpushed commits, and a checkout whose folder is gone, against the real git.</summary>
[Trait("Category", "Integration")]
public sealed class GitCliStatusShould : GitCliTests
{
    [Fact]
    public async Task LeaveTheIndexUnwrittenByStatus()
    {
        await CreateRepositoryWithOneCommitAsync();
        string readme = Path.Combine(Repository, "README.md");
        string index = Path.Combine(Repository, ".git", "index");
        File.SetLastWriteTimeUtc(readme, DateTime.UtcNow.AddMinutes(5));
        await File.WriteAllTextAsync(Path.Combine(Repository, "new.txt"), "untracked", TestContext.Current.CancellationToken);
        DateTime before = File.GetLastWriteTimeUtc(index);
        long size = new FileInfo(index).Length;
        await Task.Delay(1100, TestContext.Current.CancellationToken);

        (await Git.CountChangedFilesAsync(Repository, TestContext.Current.CancellationToken)).ShouldBe(1);

        File.GetLastWriteTimeUtc(index).ShouldBe(before);
        new FileInfo(index).Length.ShouldBe(size);
    }

    [Fact]
    public async Task NotCountATouchedUnchangedFile()
    {
        await CreateRepositoryWithOneCommitAsync();
        File.SetLastWriteTimeUtc(Path.Combine(Repository, "README.md"), DateTime.UtcNow.AddMinutes(5));

        (await Git.CountChangedFilesAsync(Repository, TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task ListTheUnpushedCommitsNewestFirstUpToTheLimit()
    {
        await CreateRepositoryWithOneCommitAsync();
        foreach (string subject in new[] { "Add the refund rule", "Retry the refund twice" })
        {
            await File.AppendAllTextAsync(Path.Combine(Repository, "README.md"), subject, TestContext.Current.CancellationToken);
            await RunGitAsync("commit", "-q", "-am", subject);
        }

        IReadOnlyList<UnpushedCommit> commits = await Git.UnpushedCommitsAsync(Repository, 2, TestContext.Current.CancellationToken);

        commits.Select(commit => commit.Subject).ShouldBe(["Retry the refund twice", "Add the refund rule"]);
        commits.ShouldAllBe(commit => commit.Hash.Length >= 7);
        commits[0].At.ShouldBeGreaterThan(DateTimeOffset.UnixEpoch);
    }

    [Fact]
    public async Task ListTheChangedAndUntrackedFilesUpToTheLimit()
    {
        await CreateRepositoryWithOneCommitAsync();
        await File.AppendAllTextAsync(Path.Combine(Repository, "README.md"), "changed", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(Repository, "Refunds.cs"), "new", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(Repository, "Retry.cs"), "new", TestContext.Current.CancellationToken);

        IReadOnlyList<string> files = await Git.ChangedFilesAsync(Repository, 2, TestContext.Current.CancellationToken);

        files.ShouldBe(["README.md", "Refunds.cs"]);
    }

    [Fact]
    public async Task ListAChangedFileByItsOwnName()
    {
        await CreateRepositoryWithOneCommitAsync();
        await File.WriteAllTextAsync(Path.Combine(Repository, "naïve.txt"), "new", TestContext.Current.CancellationToken);

        IReadOnlyList<string> files = await Git.ChangedFilesAsync(Repository, 5, TestContext.Current.CancellationToken);

        files.ShouldBe(["naïve.txt"]);
    }

    [Fact]
    public async Task AnswerNothingForAFolderThatWasDeleted()
    {
        await CreateRepositoryWithOneCommitAsync();
        await Git.AddWorktreeAsync(Repository, Worktree, "fix-123", "main", TestContext.Current.CancellationToken);
        Directory.Delete(Worktree, recursive: true);

        (await Git.LocateAsync(Worktree, TestContext.Current.CancellationToken)).ShouldBe(new GitLocationRead.Failed());
        (await Git.CurrentBranchAsync(Worktree, TestContext.Current.CancellationToken)).ShouldBeNull();
        (await Git.OriginUrlAsync(Worktree, TestContext.Current.CancellationToken)).ShouldBeNull();
        (await Git.DefaultRemoteBranchAsync(Worktree, TestContext.Current.CancellationToken)).ShouldBeNull();
        (await Git.LastCommitAtAsync(Worktree, TestContext.Current.CancellationToken)).ShouldBeNull();
        (await Git.IsMergedAsync(Worktree, "fix-123", "main", TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public async Task ThrowAGitExceptionForACommandInAFolderThatWasDeleted()
    {
        await CreateRepositoryWithOneCommitAsync();
        await Git.AddWorktreeAsync(Repository, Worktree, "fix-123", "main", TestContext.Current.CancellationToken);
        Directory.Delete(Worktree, recursive: true);

        await Should.ThrowAsync<GitException>(() => Git.CountChangedFilesAsync(Worktree, TestContext.Current.CancellationToken));
    }
}