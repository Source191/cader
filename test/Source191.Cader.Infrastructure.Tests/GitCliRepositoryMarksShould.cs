using Source191.Cader.Adapters.Files;
using Source191.Cader.Application;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Collections.Concurrent;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>What the real git writes in a repository's git folder, and whether the change filter marks the repository for it.</summary>
[Trait("Category", "Integration")]
public sealed class GitCliRepositoryMarksShould : GitCliTests
{
    // Long enough for the watcher to deliver a command's last changes before the next command runs.
    private static readonly TimeSpan Settling = TimeSpan.FromMilliseconds(400);

    /// <summary>
    /// Every git command whose result a worktrees row shows writes, in the repository's git folder, a name the change
    /// filter marks the repository for, so the scan after it never reuses the layout read before it.
    /// </summary>
    [Fact]
    public async Task MarkTheRepositoryForEveryCommandARowDependsOn()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await CloneABareOriginAsync();
        await RunGitAsync("branch", "spike");
        ConcurrentQueue<FolderChange> heard = new();
        using IDisposable watch = new FolderChanges().Watch(FolderPath.From(Path.Combine(Repository, ".git")), subfolders: true, heard.Enqueue);
        string pruned = Path.Combine(Root, "Northwind.Orders-fix-125");

        (string Command, Func<Task> Run)[] commands =
        [
            ("worktree add", () => Git.AddWorktreeAsync(Repository, Worktree, "fix-123", "main", cancellationToken)),
            ("commit in a worktree", () => CommitInAsync(Worktree, "Fix.cs", "class Fix;")),
            ("commit in the main checkout", () => CommitInAsync(Repository, "Main.cs", "class Main;")),
            ("switch", () => OutputOfGitAsync(Worktree, "switch", "-q", "-c", "fix-124")),
            ("branch create", () => RunGitAsync("branch", "spike-2")),
            ("branch delete", () => RunGitAsync("branch", "-D", "spike-2")),
            ("upstream set", () => RunGitAsync("branch", "--set-upstream-to=origin/main", "spike")),
            ("worktree lock", () => RunGitAsync("worktree", "lock", Worktree)),
            ("worktree unlock", () => RunGitAsync("worktree", "unlock", Worktree)),
            ("fetch from a local remote", async () =>
            {
                await PushFromElsewhereAsync("Tax.cs", "class Tax;");
                await RunGitAsync("fetch", "-q", "origin");
            }),
            ("rebase", () => OutputOfGitAsync(Worktree, "rebase", "-q", "origin/main")),
            ("references packed", () => RunGitAsync("pack-refs", "--all")),
            ("origin pruned", async () =>
            {
                await OutputOfGitAsync(Elsewhere, "push", "-q", "origin", "main:gone");
                await RunGitAsync("fetch", "-q", "origin");
                await OutputOfGitAsync(Elsewhere, "push", "-q", "origin", "--delete", "gone");
                await Eventually.QuietAsync(heard, Settling);
                heard.Clear();
                await Git.PruneOriginAsync(FolderPath.From(Repository), cancellationToken);
            }),
            ("worktree remove", () => Git.RemoveWorktreeAsync(Repository, Worktree, force: true, cancellationToken)),
            ("worktree prune", async () =>
            {
                await Git.AddWorktreeAsync(Repository, pruned, "fix-125", "main", cancellationToken);
                Directory.Delete(pruned, recursive: true);
                await Eventually.QuietAsync(heard, Settling);
                heard.Clear();
                await Git.PruneWorktreesAsync(Repository, cancellationToken);
            }),
        ];

        foreach ((string command, Func<Task> run) in commands)
        {
            await Eventually.QuietAsync(heard, Settling);
            heard.Clear();
            await run();
            await Eventually.UntilAsync(() => heard.Any(MarksTheRepository), $"{command} wrote nothing that marks the repository");
        }
    }

    /// <summary>The scan's own reads, Cader's pull request lookups' and the detail pane's never write a name that marks the repository, or every scan would make the next read it again.</summary>
    [Fact]
    public async Task LeaveTheRepositoryUnmarkedByTheScansOwnReads()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await CloneABareOriginAsync();
        await Git.AddWorktreeAsync(Repository, Worktree, "fix-123", "main", cancellationToken);
        await RunGitAsync("branch", "spike");
        await CommitInAsync(Worktree, "Fix.cs", "class Fix;");
        CommitId head = CommitId.From(await OutputOfGitAsync(Repository, "rev-parse", "main"));
        File.SetLastWriteTimeUtc(Path.Combine(Worktree, "README.md"), DateTime.UtcNow.AddMinutes(5));
        ConcurrentQueue<FolderChange> heard = new();
        using IDisposable watch = new FolderChanges().Watch(FolderPath.From(Path.Combine(Repository, ".git")), subfolders: true, heard.Enqueue);
        await Eventually.QuietAsync(heard, Settling);
        heard.Clear();
        FolderPath repository = FolderPath.From(Repository);

        await Git.ListWorktreesAsync(Repository, cancellationToken);
        await Git.ListBranchesAsync(repository, cancellationToken);
        await Git.DefaultRemoteBranchAsync(Repository, cancellationToken);
        await Git.CountCommitsOnNoRemoteAsync(repository, BranchName.From("spike"), cancellationToken);
        await Git.CountCommitsAfterAsync(repository, "refs/heads/fix-123", head, cancellationToken);
        await Git.BranchCreatedAtAsync(repository, BranchName.From("fix-123"), cancellationToken);
        await Git.OriginUrlAsync(Repository, cancellationToken);
        foreach (string checkout in new[] { Repository, Worktree })
        {
            await Git.CountChangedFilesAsync(checkout, cancellationToken);
            await Git.CountUnpushedCommitsAsync(checkout, cancellationToken);
            await Git.LastCommitAtAsync(checkout, cancellationToken);
            await Git.UnpushedCommitsAsync(checkout, 20, cancellationToken);
            await Git.ChangedFilesAsync(checkout, 20, cancellationToken);
            await Git.LocateAsync(checkout, cancellationToken);
            await Git.CurrentBranchAsync(checkout, cancellationToken);
        }

        await Eventually.QuietAsync(heard, Settling);
        heard.Where(MarksTheRepository).ShouldBeEmpty();
    }

    private static bool MarksTheRepository(FolderChange change)
    {
        return ChangeFilter.EffectOf(WatchKind.Repository, change) is not ChangeEffect.None;
    }
}