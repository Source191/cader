using Microsoft.Extensions.FileSystemGlobbing;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
namespace Source191.Cader.Adapters.Git;

/// <summary>
/// Copies the gitignored files a repository's .worktreeinclude names into a new worktree, the way Claude Code
/// does for the worktrees it creates itself. Patterns use the globbing subset of .gitignore syntax; a ! line excludes
/// what it matches whatever line includes it, and nothing is copied through a folder of the worktree that is a link.
/// </summary>
public sealed class WorktreeIncludeCopier(IGit git) : IWorktreeIncludeCopier
{
    private const string IncludeFileName = ".worktreeinclude";

    public async Task<IReadOnlyList<string>> CopyAsync(FolderPath repository, FolderPath worktree, CancellationToken cancellationToken)
    {
        string includeFile = Path.Combine(repository.Value, IncludeFileName);
        if (!File.Exists(includeFile))
        {
            return [];
        }

        IReadOnlyList<string> patterns = await ReadPatternsAsync(includeFile, cancellationToken);
        IReadOnlyList<string> ignored = await git.ListIgnoredFilesAsync(repository.Value, cancellationToken);
        Matcher matcher = new();
        matcher.AddIncludePatterns(patterns.Where(pattern => !pattern.StartsWith('!')).Select(ToGlob));
        matcher.AddExcludePatterns(patterns.Where(pattern => pattern.StartsWith('!')).Select(pattern => ToGlob(pattern[1..])));

        List<string> copied = [];
        foreach (string relative in matcher.Match(ignored).Files.Select(match => match.Path))
        {
            string source = Path.Combine(repository.Value, relative.Replace('/', Path.DirectorySeparatorChar));
            string target = Path.Combine(worktree.Value, relative.Replace('/', Path.DirectorySeparatorChar));
            if (PassesThroughALink(worktree.Value, target))
            {
                continue;
            }

            if (Path.GetDirectoryName(target) is string folder)
            {
                Directory.CreateDirectory(folder);
            }

            File.Copy(source, target, overwrite: true);
            copied.Add(relative);
        }

        return copied;
    }

    /// <summary>
    /// Whether a folder between the worktree and the file is a junction or symbolic link, which would lead the copy out of
    /// the worktree. The worktree's own folder is where the user chose to put it, so it is not checked.
    /// </summary>
    private static bool PassesThroughALink(string worktree, string target)
    {
        for (DirectoryInfo? folder = new FileInfo(target).Directory; folder is not null && folder.FullName.Length > worktree.Length; folder = folder.Parent)
        {
            if (folder.Exists && folder.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// .gitignore rules differ from globs in two ways that matter here: a pattern with no slash matches at any
    /// depth, and a trailing slash names a whole directory. A leading slash anchors to the root, as a glob already does.
    /// </summary>
    private static string ToGlob(string pattern)
    {
        string glob = pattern.TrimStart('/');
        if (glob.EndsWith('/'))
        {
            glob += "**";
        }

        bool anchored = pattern.StartsWith('/');
        bool hasSlash = glob.TrimEnd('/').Contains('/');

        return anchored || hasSlash ? glob : $"**/{glob}";
    }

    private static async Task<IReadOnlyList<string>> ReadPatternsAsync(string includeFile, CancellationToken cancellationToken)
    {
        string[] lines = await File.ReadAllLinesAsync(includeFile, cancellationToken);

        return [.. lines
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))];
    }
}