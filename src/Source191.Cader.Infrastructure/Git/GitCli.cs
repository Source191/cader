using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;

namespace Source191.Cader.Adapters.Git;

/// <summary>
/// Runs git by the full path it was given, so
/// <see href="https://learn.microsoft.com/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessw">Windows
/// never resolves a bare name against the current directory</see>.
/// </summary>
public sealed class GitCli(IProcessRunner processes, string executable, TimeProvider time) : IGit
{
    // An email change is rare and only flips an origin branch's yours-flag, so ten minutes of staleness costs nothing a scan needs.
    private static readonly TimeSpan EmailKept = TimeSpan.FromMinutes(10);

    private readonly Lock emailsGate = new();
    private readonly Dictionary<string, (DateTimeOffset ReadAt, string Email)> emails = [];

    // Windows' "The directory name is invalid": the working directory given to CreateProcess does not exist
    // (ERROR_DIRECTORY, https://learn.microsoft.com/windows/win32/debug/system-error-codes--0-499-).
    private const int ErrorDirectory = 267;

    // GIT_TERMINAL_PROMPT=0 stops git's own credential prompt and GCM_INTERACTIVE=false Git Credential Manager's prompts and
    // sign-in window, so a fetch that needs signing in fails at once with git's words (checked 14 November 2026, windows.md;
    // https://github.com/git-ecosystem/git-credential-manager/blob/main/docs/environment.md).
    private static readonly IReadOnlyDictionary<string, string> NoPrompts = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["GIT_TERMINAL_PROMPT"] = "0",
        ["GCM_INTERACTIVE"] = "false",
    };

    /// <summary>The explicit refspec updates exactly that remote-tracking branch, whatever remote.origin.fetch says; the + is git's default refspec's, which forces it.</summary>
    public Task FetchBranchAsync(FolderPath repository, RemoteBranch branch, CancellationToken cancellationToken) =>
        RunOrThrowAsync(repository.Value, ["fetch", branch.Remote, $"+refs/heads/{branch.Branch.Value}:{TrackingRef(branch)}"], NoPrompts, cancellationToken);

    public Task PruneOriginAsync(FolderPath repository, CancellationToken cancellationToken) =>
        RunOrThrowAsync(repository.Value, ["remote", "prune", "origin"], NoPrompts, cancellationToken);

    public async Task<bool> BranchExistsAsync(FolderPath repository, BranchName branch, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(repository.Value, ["rev-parse", "--verify", "--quiet", $"refs/heads/{branch.Value}"], cancellationToken);

        return result.ExitCode == 0;
    }

    /// <summary>--ff-only: git moves the branch only when it is behind, and refuses rather than merge or overwrite a local change (https://git-scm.com/docs/git-merge).</summary>
    public Task FastForwardCheckoutAsync(FolderPath checkout, RemoteBranch target, CancellationToken cancellationToken) =>
        RunOrThrowAsync(checkout.Value, ["merge", "--ff-only", TrackingRef(target)], cancellationToken);

    /// <summary>
    /// A fetch from the repository itself: with no + in the refspec git refuses a move that is not a fast-forward, and it
    /// refuses a branch checked out in any worktree (https://git-scm.com/docs/git-fetch).
    /// </summary>
    public Task FastForwardBranchAsync(FolderPath repository, BranchName branch, RemoteBranch target, CancellationToken cancellationToken) =>
        RunOrThrowAsync(repository.Value, ["fetch", ".", $"{TrackingRef(target)}:refs/heads/{branch.Value}"], cancellationToken);

    /// <summary>The user's email is read and compared here, so it never leaves the adapter; git with none set answers no branch as yours. It is read at most once every ten minutes for a repository.</summary>
    public async Task<IReadOnlyList<GitBranch>> ListBranchesAsync(FolderPath repository, CancellationToken cancellationToken)
    {
        ProcessResult listing = await RunOrThrowAsync(repository.Value, ["for-each-ref", GitBranchListing.Format, "refs/heads", "refs/remotes/origin"], cancellationToken);

        return GitBranchListing.Parse(listing.StandardOutput, await UserEmailAsync(repository, cancellationToken));
    }

    private async Task<string> UserEmailAsync(FolderPath repository, CancellationToken cancellationToken)
    {
        DateTimeOffset now = time.GetUtcNow();
        lock (emailsGate)
        {
            if (emails.TryGetValue(repository.Key, out (DateTimeOffset ReadAt, string Email) kept) && now - kept.ReadAt < EmailKept)
            {
                return kept.Email;
            }
        }

        ProcessResult result = await RunAsync(repository.Value, ["config", "--get", "user.email"], cancellationToken);
        if (result.ExitCode != 0)
        {
            return string.Empty;
        }

        string email = result.StandardOutput.Trim();
        lock (emailsGate)
        {
            emails[repository.Key] = (now, email);
        }

        return email;
    }

    public async Task<IReadOnlyList<GitWorktreeEntry>> ListWorktreesAsync(string repository, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunOrThrowAsync(repository, ["worktree", "list", "--porcelain"], cancellationToken);

        return GitWorktreeListing.Parse(result.StandardOutput);
    }

    public Task AddWorktreeAsync(string repository, string path, string branch, string baseRef, CancellationToken cancellationToken) => RunOrThrowAsync(repository, ["worktree", "add", path, "-b", branch, baseRef], cancellationToken);

    public Task RemoveWorktreeAsync(string repository, string path, bool force, CancellationToken cancellationToken)
    {
        List<string> arguments = ["worktree", "remove"];
        if (force)
        {
            arguments.Add("--force");
        }

        arguments.Add(path);

        return RemoveAsync(repository, arguments, cancellationToken);
    }

    /// <summary>
    /// Git deletes what it can and stops at a folder a tab or program still has open ("failed to delete ...: Permission
    /// denied", or "Directory not empty" once the files are gone): read here, so no handler reads git's words.
    /// </summary>
    private async Task RemoveAsync(string repository, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(repository, arguments, cancellationToken);
        if (result.ExitCode == 0)
        {
            return;
        }

        string words = result.StandardError.Trim();
        bool inUse = words.Contains("Permission denied", StringComparison.Ordinal) || words.Contains("Directory not empty", StringComparison.Ordinal);

        throw new GitException($"git {string.Join(' ', arguments)} failed: {words}", inUse);
    }

    public async Task<int> PruneWorktreesAsync(string repository, CancellationToken cancellationToken)
    {
        // Git 2.55 on Windows prints nothing for --verbose, so the count comes from the listings either side.
        // Without --expire now, git keeps stale registrations younger than gc.worktreePruneExpire (three months)
        // (https://git-scm.com/docs/git-worktree).
        int before = (await ListWorktreesAsync(repository, cancellationToken)).Count;
        await RunOrThrowAsync(repository, ["worktree", "prune", "--expire", "now"], cancellationToken);
        int after = (await ListWorktreesAsync(repository, cancellationToken)).Count;

        return before - after;
    }

    public async Task<int> CountChangedFilesAsync(string worktree, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunOrThrowAsync(worktree, ["status", "--porcelain"], cancellationToken);

        return Lines(result.StandardOutput).Count;
    }

    public async Task<int> CountUnpushedCommitsAsync(string worktree, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunOrThrowAsync(worktree, ["rev-list", "--count", "HEAD", "--not", "--remotes"], cancellationToken);

        return CountOrThrow(result);
    }

    /// <summary>Only a full ref name is given to git, so no revision can be read as one of rev-list's options.</summary>
    public async Task<int?> CountCommitsAfterAsync(FolderPath repository, string revision, CommitId head, CancellationToken cancellationToken)
    {
        if (!revision.StartsWith("refs/", StringComparison.Ordinal))
        {
            return null;
        }

        ProcessResult after = await RunAsync(repository.Value, ["rev-list", revision, "--not", head.Value], cancellationToken);
        if (after.ExitCode != 0)
        {
            return null;
        }

        List<string> afterHead = Lines(after.StandardOutput);
        if (afterHead.Count == 0)
        {
            return 0;
        }

        // Without origin/HEAD nothing says what main is, so every commit after the head counts.
        ProcessResult lacking = await RunAsync(repository.Value, ["rev-list", "--no-merges", "--cherry-pick", "--right-only", $"refs/remotes/origin/HEAD...{revision}"], cancellationToken);

        return lacking.ExitCode == 0 ? afterHead.Intersect(Lines(lacking.StandardOutput), StringComparer.Ordinal).Count() : afterHead.Count;
    }

    public async Task<int> CountCommitsOnNoRemoteAsync(FolderPath repository, BranchName branch, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunOrThrowAsync(repository.Value, ["rev-list", "--count", $"refs/heads/{branch.Value}", "--not", "--remotes"], cancellationToken);

        return CountOrThrow(result);
    }

    /// <summary>
    /// The full ref name keeps the branch from reading as an option. --date=unix makes each entry's selector
    /// branch@{seconds}; the last line is the oldest entry, which git writes as "branch: Created from ..." for git branch,
    /// checkout -b, switch -c and worktree add -b, and which a rename carries with the reflog.
    /// </summary>
    public async Task<DateTimeOffset?> BranchCreatedAtAsync(FolderPath repository, BranchName branch, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(repository.Value, ["reflog", "show", "--date=unix", "--format=%gd%x09%gs", $"refs/heads/{branch.Value}"], cancellationToken);

        return result.ExitCode == 0 && Lines(result.StandardOutput) is [.., string oldest] ? CreationIn(oldest) : null;
    }

    private static DateTimeOffset? CreationIn(string entry) =>
        entry.Split('\t', 2) is [string selector, string subject]
        && subject.StartsWith("branch: Created from", StringComparison.Ordinal)
        && selector.EndsWith('}')
        && selector.LastIndexOf("@{", StringComparison.Ordinal) is int start and >= 0
        && long.TryParse(selector[(start + 2)..^1], NumberStyles.None, CultureInfo.InvariantCulture, out long seconds)
        && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds()
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
    public async Task<IReadOnlyList<UnpushedCommit>> UnpushedCommitsAsync(string worktree, int limit, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunOrThrowAsync(worktree, ["log", "-n", limit.ToString(CultureInfo.InvariantCulture), "--format=%h%x09%cI%x09%s", "HEAD", "--not", "--remotes"], cancellationToken);

        return [.. Lines(result.StandardOutput).Select(UnpushedCommitOf).OfType<UnpushedCommit>()];
    }

    public async Task<IReadOnlyList<string>> ChangedFilesAsync(string worktree, int limit, CancellationToken cancellationToken)
    {
        // core.quotePath off, or git writes a name with letters beyond ASCII as an octal escape in quotes ("na\303\257ve.txt").
        ProcessResult result = await RunOrThrowAsync(worktree, ["-c", "core.quotePath=false", "status", "--porcelain"], cancellationToken);

        // A porcelain line is two status letters (the first may be a space, so lines are not trimmed), a space and the path
        // (https://git-scm.com/docs/git-status).
        return [.. result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')).Where(line => line.Length > 3).Select(line => line[3..]).Take(limit)];
    }

    public async Task<DateTimeOffset?> LastCommitAtAsync(string worktree, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(worktree, ["log", "-1", "--format=%cI"], cancellationToken);

        return result.ExitCode == 0 && DateTimeOffset.TryParse(result.StandardOutput.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset at)
            ? at
            : null;
    }

    /// <summary>The name follows --, so a branch named like a switch (-x, made with git update-ref) is still a name.</summary>
    public Task DeleteBranchAsync(string repository, string branch, bool force, CancellationToken cancellationToken) => RunOrThrowAsync(repository, ["branch", force ? "-D" : "-d", "--", branch], cancellationToken);

    public async Task<string?> DefaultRemoteBranchAsync(string repository, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(repository, ["symbolic-ref", "--short", "refs/remotes/origin/HEAD"], cancellationToken);

        return result.ExitCode == 0 ? result.StandardOutput.Trim() : null;
    }

    public async Task<bool> IsMergedAsync(string repository, string branch, string into, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(repository, ["merge-base", "--is-ancestor", branch, into], cancellationToken);

        return result.ExitCode == 0;
    }

    public async Task<string?> CurrentBranchAsync(string directory, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(directory, ["branch", "--show-current"], cancellationToken);
        string branch = result.StandardOutput.Trim();

        return result.ExitCode == 0 && branch.Length > 0 ? branch : null;
    }

    public async Task<string?> RepositoryRootAsync(string directory, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(directory, ["rev-parse", "--show-toplevel"], cancellationToken);

        return result.ExitCode == 0 ? ToWindowsPath(result.StandardOutput) : null;
    }

    public async Task<string?> MainCheckoutOfAsync(string directory, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(directory, ["rev-parse", "--path-format=absolute", "--git-common-dir"], cancellationToken);
        if (result.ExitCode != 0)
        {
            return null;
        }

        return Path.GetDirectoryName(ToWindowsPath(result.StandardOutput));
    }

    /// <summary>
    /// One run asks for both answers; they come on two lines in the order asked
    /// (<see href="https://git-scm.com/docs/git-rev-parse">git rev-parse</see>). Anything but two lines is no answer.
    /// </summary>
    public async Task<GitLocation?> LocateAsync(string directory, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(directory, ["rev-parse", "--path-format=absolute", "--show-toplevel", "--git-common-dir"], cancellationToken);
        if (result.ExitCode != 0 || Lines(result.StandardOutput) is not [string top, string common])
        {
            return null;
        }

        string root = ToWindowsPath(top);

        return new GitLocation(root, Path.GetDirectoryName(ToWindowsPath(common)) ?? root);
    }

    public async Task<string?> OriginUrlAsync(string repository, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(repository, ["remote", "get-url", "origin"], cancellationToken);

        return result.ExitCode == 0 ? result.StandardOutput.Trim() : null;
    }

    public async Task<IReadOnlyList<string>> ListIgnoredFilesAsync(string repository, CancellationToken cancellationToken)
    {
        // -z because git quotes a name with non-ASCII characters in its line-based listing ("Caf\303\251.env")
        // (https://git-scm.com/docs/git-ls-files).
        ProcessResult result = await RunOrThrowAsync(repository, ["ls-files", "--others", "--ignored", "--exclude-standard", "-z"], cancellationToken);

        return NulSeparated(result.StandardOutput);
    }

    private Task<ProcessResult> RunOrThrowAsync(string directory, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        RunOrThrowAsync(directory, arguments, ReadOnlyDictionary<string, string>.Empty, cancellationToken);

    private async Task<ProcessResult> RunOrThrowAsync(string directory, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string> variables, CancellationToken cancellationToken)
    {
        ProcessResult result = await RunAsync(directory, arguments, variables, cancellationToken);
        if (result.ExitCode != 0)
        {
            throw new GitException($"git {string.Join(' ', arguments)} failed: {result.StandardError.Trim()}", inUse: false);
        }

        return result;
    }

    private Task<ProcessResult> RunAsync(string directory, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        RunAsync(directory, arguments, ReadOnlyDictionary<string, string>.Empty, cancellationToken);

    // A folder deleted by hand (a removed worktree) stops git starting at all, so it answers like any failed git run.
    // Any other start failure (git not installed is ERROR_FILE_NOT_FOUND) still surfaces
    // (https://learn.microsoft.com/windows/win32/debug/system-error-codes--0-499-).
    private async Task<ProcessResult> RunAsync(string directory, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string> variables, CancellationToken cancellationToken)
    {
        try
        {
            return await processes.RunAsync(new ProcessRequest(executable, arguments, new WorkingFolder.At(directory)) { Variables = WithNoOptionalLocks(variables) }, cancellationToken);
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == ErrorDirectory)
        {
            return new ProcessResult(ExitCode: -1, StandardOutput: string.Empty, StandardError: $"the folder {directory} does not exist");
        }
    }

    // GIT_OPTIONAL_LOCKS=0 stops git taking locks it can do without, which for a read is `git status` rewriting the index and holding index.lock
    // while a session commits in that worktree (https://git-scm.com/docs/git#Documentation/git.txt-codeGITOPTIONALLOCKScode). A command that needs a lock still takes it.
    private static Dictionary<string, string> WithNoOptionalLocks(IReadOnlyDictionary<string, string> variables) =>
        new(variables, StringComparer.Ordinal) { ["GIT_OPTIONAL_LOCKS"] = "0" };

    // An unreadable count is a failed command too, so the scan's catch for GitException covers it.
    private static int CountOrThrow(ProcessResult result) => TryCount(result, out int count)
        ? count
        : throw new GitException($"git rev-list --count gave '{result.StandardOutput.Trim()}', not a number", inUse: false);

    private static bool TryCount(ProcessResult result, out int count) => int.TryParse(result.StandardOutput.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out count);

    private static List<string> Lines(string output) => [.. output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    // Names are kept exactly as git writes them: a file name can begin or end with a space.
    private static List<string> NulSeparated(string output) => [.. output.Split('\0', StringSplitOptions.RemoveEmptyEntries)];

    private static string ToWindowsPath(string output) => output.Trim().Replace('/', Path.DirectorySeparatorChar);

    private static string TrackingRef(RemoteBranch branch) => $"refs/remotes/{branch.Remote}/{branch.Branch.Value}";

    /// <summary>A hash, a commit time and a subject, tab-separated; a line that is not is skipped.</summary>
    private static UnpushedCommit? UnpushedCommitOf(string line)
    {
        string[] parts = line.Split('\t', 3);

        return parts.Length == 3 && DateTimeOffset.TryParse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset at)
            ? new UnpushedCommit(parts[0], at, parts[2])
            : null;
    }
}