using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// The copy of Cader that runs and the others on this machine, which share its settings and its Windows Terminal profiles: the
/// install script's, winget's, the local build, and any the PATH finds elsewhere. <c>install.ps1</c> looks in the same places.
/// </summary>
public sealed class InstalledCopies(FolderPath program, InstallKind kind, UpdateChannel channel, FolderPath localAppData, FolderPath programFiles, IReadOnlyList<string> pathFolders, IFolders folders)
{
    private const string Executable = "cader.exe";
    private const string PackagePrefix = "Source191.Cader_";

    private FolderPath[] WingetFolders => [localAppData.Combine(@"Microsoft\WinGet"), programFiles.Combine("WinGet")];

    /// <summary>Throws what the file system throws for a folder that cannot be read.</summary>
    public SetupState.ThisCopy Read() => new(kind, channel, program, [.. Places().Where(HoldsCader).Where(place => !place.Equals(program)).DistinctBy(place => place.Key)]);

    /// <summary>winget's Links folders are on the PATH and hold only a link to a package, so they are no copy of their own.</summary>
    private IEnumerable<FolderPath> Places() =>
    [
        localAppData.Combine(@"Programs\Cader"),
        .. WingetFolders.SelectMany(Packages),
        localAppData.Combine(@"Cader\local"),
        .. pathFolders.Parsed<FolderPath>().Where(folder => !WingetFolders.Any(winget => folder.Equals(winget.Combine("Links")))),
    ];

    private IEnumerable<FolderPath> Packages(FolderPath winget)
    {
        string packages = winget.Combine("Packages").Value;

        return folders.DirectoryExists(packages)
            ? folders.Directories(packages).Parsed<FolderPath>().Where(folder => folder.Name.StartsWith(PackagePrefix, StringComparison.OrdinalIgnoreCase))
            : [];
    }

    private bool HoldsCader(FolderPath folder) => folders.FileExists(folder.Combine(Executable).Value);
}