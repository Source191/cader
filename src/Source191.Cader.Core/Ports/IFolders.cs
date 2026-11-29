using System.Diagnostics.CodeAnalysis;

namespace Source191.Cader.Ports;

/// <summary>
/// The little the read models and the worktree actions need from the file system: existence, the folders and files
/// under a path, whether a folder is empty, the lines of a small text file such as a .git pointer, and a file's stamp. Paths in are
/// full paths; paths out are full paths too. Implemented over System.IO at the boundary and faked in tests.
/// </summary>
public interface IFolders
{
    bool DirectoryExists(string path);

    bool FileExists(string path);

    /// <summary>The folders directly under <paramref name="path"/>, in no particular order.</summary>
    IEnumerable<string> Directories(string path);

    /// <summary>Every file under <paramref name="path"/> at any depth, enumerated lazily so a caller can stop early.</summary>
    IEnumerable<string> Files(string path);

    /// <summary>The files directly in <paramref name="path"/>, none of the folders beneath it; nothing when the folder is missing.</summary>
    IEnumerable<string> FilesIn(string path);

    /// <summary>True when the folder holds neither files nor folders; false for one that holds something, has gone or cannot be read.</summary>
    bool IsEmpty(string path);

    IEnumerable<string> Lines(string file);

    /// <summary>The file's length and last write time, read without opening it; false for a file that is missing or cannot be read.</summary>
    bool TryStampOf(string file, [MaybeNullWhen(false)] out FileStamp stamp);
}