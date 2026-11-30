namespace Source191.Cader.Adapters.Files;

/// <summary>
/// The folder the console's own files sit in (<c>CHANGELOG.md</c>, <c>logo.ico</c>). winget puts a portable package in a
/// folder of its own and adds a symbolic link to it in a links folder on the PATH; started through that link, .NET answers
/// the link's folder for <see cref="AppContext.BaseDirectory"/> (checked 3 November 2026, windows.md), so a process
/// started through a link reads beside the link's final target. Anything else (a program started directly, or a process path that cannot be read) keeps the
/// base directory.
/// </summary>
public static class ProgramFolder
{
    public static string Of(string baseDirectory, string? processPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);
        if (string.IsNullOrEmpty(processPath))
        {
            return baseDirectory;
        }

        return LinkTarget(processPath) is string target ? Path.GetDirectoryName(target) ?? baseDirectory : baseDirectory;
    }

    /// <summary>Whether two paths name one program: the same path, or one winget's link to the other, in any case.</summary>
    public static bool AreOneProgram(string first, string second) =>
        string.Equals(LinkTarget(first) ?? first, LinkTarget(second) ?? second, StringComparison.OrdinalIgnoreCase);

    /// <summary>The file a link ends at; null for a file that is no link, is missing or cannot be read.</summary>
    private static string? LinkTarget(string path)
    {
        try
        {
            return File.ResolveLinkTarget(path, returnFinalTarget: true)?.FullName;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}