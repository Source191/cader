using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.ComponentModel;

namespace Source191.Cader.Adapters.Processes;

/// <summary>
/// Finds each preset's real executable. VS Code is found through the code.cmd shim on the PATH (the executable sits
/// two folders up, beside the shim's bin folder) or its usual install folders, but the shim itself is never answered,
/// because Windows would run it through cmd.exe. Visual Studio is the newest install
/// <see href="https://github.com/microsoft/vswhere">vswhere</see> names, run by its full path. Rider is the newest
/// install, by the build its build.txt names and then by number-aware order of the full path, under Program Files, in JetBrains Toolbox 1.x's apps folder or in a folder of
/// the user's Programs folder (Toolbox 2.x), and Explorer is the Windows folder's.
/// </summary>
public sealed class EditorLocator(IFolders folders, IProcessRunner processes, EditorFolders where) : IEditorLocator
{
    public async Task<ProgramLocation> LocateAsync(EditorPreset preset, CancellationToken cancellationToken)
    {
        string? executable = preset switch
        {
            EditorPreset.VsCode => FirstExisting([.. CodeBesideTheShim(), Path.Combine(where.UserPrograms, "Microsoft VS Code", "Code.exe"), Path.Combine(where.ProgramFiles, "Microsoft VS Code", "Code.exe")]),
            EditorPreset.VisualStudio => await VisualStudioAsync(cancellationToken),
            EditorPreset.Rider => NewestRider(),
            EditorPreset.Explorer => Path.Combine(where.Windows, "explorer.exe"),
            EditorPreset.Custom => null,
        };

        return executable is null ? new ProgramLocation.Missing() : new ProgramLocation.Found(executable);
    }

    private IEnumerable<string> CodeBesideTheShim()
    {
        return Processes.PathFolders.Searchable(where.PathFolders)
            .Where(folder => folders.FileExists(Path.Combine(folder, "code.cmd")))
            .Select(folder => Path.Combine(folder, "..", "Code.exe"))
            .Select(Path.GetFullPath);
    }

    private string? FirstExisting(IEnumerable<string> candidates) => candidates.FirstOrDefault(folders.FileExists);

    private string? NewestRider()
    {
        string jetBrains = Path.Combine(where.ProgramFiles, "JetBrains");
        string toolbox = Path.Combine(where.LocalAppData, "JetBrains", "Toolbox", "apps", "Rider");

        // Toolbox keeps <channel>\<build>\bin; walking only those levels avoids listing every file of the IDE.
        // Toolbox 2.0 and later install each IDE in a folder of its own under the user's Programs folder, whatever it is called.
        IEnumerable<string> installs = [.. Children(jetBrains), .. Children(toolbox).SelectMany(Children), .. Children(where.UserPrograms)];

        Comparer<string> byNumber = Comparer<string>.Create(NumberAwareOrder.Compare);

        return installs
            .Where(install => folders.FileExists(Path.Combine(install, "bin", "rider64.exe")))
            .OrderByDescending(BuildOf, byNumber)
            .ThenByDescending(install => install, byNumber)
            .Select(install => Path.Combine(install, "bin", "rider64.exe"))
            .FirstOrDefault();
    }

    /// <summary>
    /// The build an install's <c>build.txt</c> names (<c>RD-261.22158.277</c> gives <c>261.22158.277</c>), the same whichever
    /// place installed it, or empty, which ranks below any build, when there is none to read.
    /// </summary>
    private string BuildOf(string install)
    {
        string file = Path.Combine(install, "build.txt");
        try
        {
            string line = folders.FileExists(file) ? folders.Lines(file).FirstOrDefault() ?? string.Empty : string.Empty;

            return line.Trim().Split('-') is [_, string build] ? build : string.Empty;
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    private IEnumerable<string> Children(string folder) => folders.DirectoryExists(folder) ? folders.Directories(folder) : [];

    private async Task<string?> VisualStudioAsync(CancellationToken cancellationToken)
    {
        string vswhere = Path.Combine(where.ProgramFilesX86, "Microsoft Visual Studio", "Installer", "vswhere.exe");
        if (!folders.FileExists(vswhere))
        {
            return null;
        }

        ProcessResult result;
        try
        {
            result = await processes.RunAsync(new ProcessRequest(vswhere, ["-latest", "-property", "productPath"], WorkingFolder.Inherit), cancellationToken);
        }
        catch (Exception exception) when (exception is ProcessTimedOutException or Win32Exception)
        {
            // A vswhere that will not start or never answers names no Visual Studio, as one that exits with an error does.
            return null;
        }

        string? productPath = result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();

        return result.ExitCode == 0 && productPath is not null && folders.FileExists(productPath) ? productPath : null;
    }
}