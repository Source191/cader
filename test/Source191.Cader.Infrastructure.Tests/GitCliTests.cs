using Source191.Cader.Adapters.Git;
using Source191.Cader.Adapters.Processes;
using Source191.Cader.Ports;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>
/// A throwaway repository under the temp folder for the classes that drive the real git. xunit runs one class's tests one
/// after another and different classes side by side, so the tests are in several classes, by what they ask of git.
/// </summary>
public abstract class GitCliTests : IDisposable
{
    protected string Root { get; } = Path.Combine(Path.GetTempPath(), "test-git-" + Guid.NewGuid().ToString("N"));

    protected GitCli Git { get; } = new(new ProcessRunner(TimeSpan.FromMinutes(1)), "git", TimeProvider.System);

    protected string Repository => Path.Combine(Root, "Northwind.Orders");

    protected string Worktree => Path.Combine(Root, "Northwind.Orders-fix-123");

    protected string Origin => Path.Combine(Root, "Northwind.Orders.git");

    protected string Elsewhere => Path.Combine(Root, "elsewhere", "Northwind.Orders");

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || !Directory.Exists(Root))
        {
            return;
        }

        foreach (string file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(Root, recursive: true);
    }

    protected async Task CreateRepositoryWithOneCommitAsync()
    {
        Directory.CreateDirectory(Repository);
        await RunGitAsync("init", "-q", "-b", "main");
        await RunGitAsync("config", "user.email", "tests@example.test");
        await RunGitAsync("config", "user.name", "Cader Tests");
        await File.WriteAllTextAsync(Path.Combine(Repository, "README.md"), "# test");
        await RunGitAsync("add", "-A");
        await RunGitAsync("commit", "-q", "-m", "init");
    }

    protected async Task RunGitAsync(params string[] arguments)
    {
        await OutputOfGitAsync(Repository, arguments);
    }

    /// <summary>
    /// A bare repository in the temp folder stands for origin, never the network: a first checkout makes the first commit
    /// and pushes it, and the repository under test is a clone of origin, so it has origin/HEAD as a real clone does.
    /// </summary>
    protected async Task CloneABareOriginAsync()
    {
        Directory.CreateDirectory(Elsewhere);
        await OutputOfGitAsync(Root, "init", "-q", "--bare", "-b", "main", Origin);
        await OutputOfGitAsync(Elsewhere, "init", "-q", "-b", "main");
        await IdentifyAsync(Elsewhere);
        await CommitInAsync(Elsewhere, "README.md", "# test");
        await OutputOfGitAsync(Elsewhere, "remote", "add", "origin", Origin);
        await OutputOfGitAsync(Elsewhere, "push", "-q", "origin", "main");
        await OutputOfGitAsync(Root, "clone", "-q", Origin, Repository);
        await IdentifyAsync(Repository);
    }

    /// <summary>Commits one file in the other checkout and pushes it to origin; answers the new commit.</summary>
    protected async Task<string> PushFromElsewhereAsync(string file, string content)
    {
        await CommitInAsync(Elsewhere, file, content);
        await OutputOfGitAsync(Elsewhere, "push", "-q", "origin", "main");

        return await OutputOfGitAsync(Elsewhere, "rev-parse", "HEAD");
    }

    protected static async Task CommitInAsync(string folder, string file, string content)
    {
        await File.WriteAllTextAsync(Path.Combine(folder, file), content, TestContext.Current.CancellationToken);
        await OutputOfGitAsync(folder, "add", "-A");
        await OutputOfGitAsync(folder, "commit", "-q", "-m", $"Add {file}");
    }

    protected static async Task<string> OutputOfGitAsync(string folder, params string[] arguments)
    {
        ProcessResult result = await new ProcessRunner(TimeSpan.FromMinutes(1)).RunAsync(new ProcessRequest("git", arguments, new WorkingFolder.At(folder)), TestContext.Current.CancellationToken);
        result.ExitCode.ShouldBe(0, result.StandardError);

        return result.StandardOutput.Trim();
    }

    /// <summary>Gives the repository its own identity: a CI runner has none of its own, so a commit there would fail.</summary>
    protected static async Task IdentifyAsync(string folder)
    {
        await OutputOfGitAsync(folder, "config", "user.email", "tests@example.test");
        await OutputOfGitAsync(folder, "config", "user.name", "Cader Tests");
    }
}