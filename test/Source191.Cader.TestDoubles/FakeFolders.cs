using Source191.Cader.Ports;
using System.Diagnostics.CodeAnalysis;

namespace Source191.Cader.TestDoubles;

/// <summary>An in-memory folder tree for the read models and worktree actions, keyed case-insensitively like Windows paths.</summary>
public sealed class FakeFolders : IFolders, IFolderDeleter
{
    private readonly HashSet<string> directories = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Dictionary<string, string> files = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly HashSet<string> refused = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly HashSet<string> heldOpen = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Dictionary<string, int> heldOpenForAttempts = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Dictionary<string, FileStamp> stamps = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Lock attemptGate = new();
    private readonly List<(int Count, TaskCompletionSource Reached)> attemptWaiters = [];
    private int deleteAttempts;

    /// <summary>Declares a file (and its folders) with the length and last write time <c>TryStampOf</c> answers for it.</summary>
    public FakeFolders WithStamp(string path, FileStamp stamp)
    {
        WithFile(path);
        stamps[Normalise(path)] = stamp;

        return this;
    }

    /// <summary>Only a file declared with a stamp answers one, as a missing or unreadable file answers none.</summary>
    public bool TryStampOf(string file, [MaybeNullWhen(false)] out FileStamp stamp)
    {
        string full = Normalise(file);

        return stamps.TryGetValue(full, out stamp) && files.ContainsKey(full);
    }

    /// <summary>Declares a folder and every folder above it.</summary>
    public FakeFolders WithDirectory(string path)
    {
        string? current = Normalise(path);
        while (current is not null && directories.Add(current))
        {
            current = Path.GetDirectoryName(current);
        }

        return this;
    }

    /// <summary>Declares a file (and its folders) with the given contents.</summary>
    public FakeFolders WithFile(string path, string contents = "")
    {
        string full = Normalise(path);
        WithDirectory(Path.GetDirectoryName(full)!);
        files[full] = contents;

        return this;
    }

    /// <summary>Takes a file away, as deleting it in Explorer does, leaving its folders.</summary>
    public FakeFolders WithoutFile(string path)
    {
        files.Remove(Normalise(path));

        return this;
    }

    /// <summary>Makes <c>DeleteTree</c> of the folder throw an <see cref="IOException"/>, as a folder a program holds open does.</summary>
    public FakeFolders HeldOpen(string path)
    {
        heldOpen.Add(Normalise(path));

        return this;
    }

    /// <summary>Makes <c>DeleteTree</c> of the folder throw an <see cref="IOException"/> for that many calls, then delete as usual, as a folder a closing program lets go of.</summary>
    public FakeFolders HeldOpenFor(string path, int attempts)
    {
        heldOpenForAttempts[Normalise(path)] = attempts;

        return this;
    }

    /// <summary>Makes listing the folder throw, as one Windows denies does.</summary>
    public FakeFolders Refusing(string path)
    {
        refused.Add(Normalise(path));

        return this;
    }

    public bool DirectoryExists(string path)
    {
        return directories.Contains(Normalise(path));
    }

    /// <summary>Blank text names no file, as File.Exists answers for it.</summary>
    public bool FileExists(string path)
    {
        return !string.IsNullOrWhiteSpace(path) && files.ContainsKey(Normalise(path));
    }

    public IEnumerable<string> Directories(string path)
    {
        string parent = Declared(path);
        if (refused.Contains(parent))
        {
            throw new UnauthorizedAccessException($"Access to the path '{parent}' is denied.");
        }

        return directories.Where(directory => string.Equals(Path.GetDirectoryName(directory), parent, StringComparison.OrdinalIgnoreCase));
    }

    public IEnumerable<string> Files(string path)
    {
        string prefix = Declared(path) + Path.DirectorySeparatorChar;

        return files.Keys.Where(file => file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    public IEnumerable<string> FilesIn(string path)
    {
        string parent = Normalise(path);
        if (refused.Contains(parent))
        {
            throw new UnauthorizedAccessException($"Access to the path '{parent}' is denied.");
        }

        return files.Keys.Where(file => string.Equals(Path.GetDirectoryName(file), parent, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>False for a folder that has gone or is refused, as <see cref="IFolders.IsEmpty"/> answers.</summary>
    public bool IsEmpty(string path)
    {
        string full = Normalise(path);

        return directories.Contains(full) && !refused.Contains(full) && !Files(path).Any() && !Directories(path).Any();
    }

    /// <summary>The file's lines as File.ReadLines reads them; an empty file has none. A refused file throws, as one this user may not read does.</summary>
    public IEnumerable<string> Lines(string file)
    {
        string full = Normalise(file);
        if (refused.Contains(full))
        {
            throw new UnauthorizedAccessException($"Access to the path '{full}' is denied.");
        }

        if (!files.TryGetValue(full, out string? contents))
        {
            throw new FileNotFoundException($"Could not find file '{full}'.", full);
        }

        return [.. LinesOf(contents)];
    }

    /// <summary>Each line without its line feed or carriage return, and no empty last line after a final break, as <see cref="File.ReadLines(string)"/> reads them.</summary>
    private static IEnumerable<string> LinesOf(string contents)
    {
        using StringReader reader = new(contents);
        while (reader.ReadLine() is string line)
        {
            yield return line;
        }
    }

    /// <summary>How many times a tree's deletion has been tried, held folders included.</summary>
    public int DeleteAttempts
    {
        get
        {
            lock (attemptGate)
            {
                return deleteAttempts;
            }
        }
    }

    /// <summary>Completes once a tree's deletion has been tried that many times.</summary>
    public Task WhenDeleteAttemptedAsync(int count)
    {
        lock (attemptGate)
        {
            if (deleteAttempts >= count)
            {
                return Task.CompletedTask;
            }

            TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
            attemptWaiters.Add((count, reached));
            return reached.Task;
        }
    }

    public void DeleteTree(string path)
    {
        CountADeleteAttempt();
        RefuseRootsAndRelativePaths(path);
        string full = Normalise(path);
        if (heldOpen.Contains(full) || TakeAHeldAttempt(full))
        {
            throw new IOException($"The process cannot access the file '{full}' because it is being used by another process.");
        }

        string prefix = full + Path.DirectorySeparatorChar;
        directories.RemoveWhere(directory => string.Equals(directory, full, StringComparison.OrdinalIgnoreCase) || directory.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        foreach (string file in files.Keys.Where(file => file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList())
        {
            files.Remove(file);
        }
    }

    private void CountADeleteAttempt()
    {
        lock (attemptGate)
        {
            deleteAttempts++;
            foreach ((int Count, TaskCompletionSource Reached) waiter in attemptWaiters.Where(waiter => waiter.Count <= deleteAttempts))
            {
                waiter.Reached.TrySetResult();
            }

            attemptWaiters.RemoveAll(waiter => waiter.Count <= deleteAttempts);
        }
    }

    /// <summary>True while the folder is still held for another attempt, counting this one down.</summary>
    private bool TakeAHeldAttempt(string full)
    {
        if (!heldOpenForAttempts.TryGetValue(full, out int remaining) || remaining == 0)
        {
            return false;
        }

        heldOpenForAttempts[full] = remaining - 1;

        return true;
    }

    private static void RefuseRootsAndRelativePaths(string path)
    {
        if (!Path.IsPathFullyQualified(path) || IsRoot(path))
        {
            throw new IOException($"Cader will not delete {path}: it is a drive root, a share root or a relative path.");
        }
    }

    private static bool IsRoot(string path)
    {
        string full = Path.GetFullPath(path);
        string root = Path.GetPathRoot(full) ?? full;

        return string.Equals(Path.TrimEndingDirectorySeparator(full), Path.TrimEndingDirectorySeparator(root), StringComparison.OrdinalIgnoreCase);
    }

    private string Declared(string path)
    {
        string full = Normalise(path);

        return directories.Contains(full) ? full : throw new DirectoryNotFoundException($"Could not find a part of the path '{full}'.");
    }

    private static string Normalise(string path)
    {
        return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }
}