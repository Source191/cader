using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// The releases a copy follows: a local build none; a script install the channel <c>install.ps1</c> wrote in
/// <see cref="MarkerFile"/> beside the program (<c>preview</c> with <c>-Prerelease</c>, else <c>stable</c>); everything else
/// stable releases. A missing or unreadable marker is the stable channel.
/// </summary>
public static class UpdateChannels
{
    /// <summary>The file <c>install.ps1</c> writes beside the program.</summary>
    public const string MarkerFile = "update-channel.txt";

    public static UpdateChannel Of(InstallKind kind, FolderPath program, IFolders folders) => kind switch
    {
        InstallKind.LocalBuild => UpdateChannel.Local,
        InstallKind.Script => Recorded(program, folders),
        InstallKind.Winget => UpdateChannel.Stable,
        InstallKind.ByHand => UpdateChannel.Stable,
    };

    private static UpdateChannel Recorded(FolderPath program, IFolders folders)
    {
        try
        {
            if (string.Equals(folders.Lines(Path.Combine(program.Value, MarkerFile)).FirstOrDefault()?.Trim(), "preview", StringComparison.OrdinalIgnoreCase))
            {
                return UpdateChannel.Preview;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A missing or unreadable marker is read as the stable channel.
        }

        return UpdateChannel.Stable;
    }
}