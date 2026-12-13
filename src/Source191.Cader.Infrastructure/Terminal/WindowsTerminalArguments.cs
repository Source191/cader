using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Adapters.Terminal;

/// <summary>
/// Builds the <see href="https://learn.microsoft.com/windows/terminal/command-line-arguments">wt.exe argument list</see>.
/// wt.exe splits its command line on a semicolon even inside a quoted argument, so the tab's command travels as an
/// encoded PowerShell command and every semicolon left, in a title or a folder, is escaped.
/// </summary>
public static class WindowsTerminalArguments
{
    /// <summary>
    /// The arguments for a new tab; the profile's arguments are <c>--profile</c> and its name, or none for the default
    /// profile, and PowerShell's own profile is skipped when the launch says so. PowerShell is named by its full path: a bare <c>pwsh.exe</c> is resolved by Windows Terminal's own
    /// <c>CreateProcess</c>, which on a cold start can search the caller's current folder first.
    /// </summary>
    public static IReadOnlyList<string> ForTab(TabLaunch launch, IReadOnlyList<string> profile, string pwsh)
    {
        string[] arguments =
        [
            "-w", "0", "new-tab",
            .. profile,
            "--title", launch.Title,
            "--tabColor", launch.Colour.Hex,
            "--suppressApplicationTitle",
            "--startingDirectory", launch.StartingDirectory.Value,
            pwsh, .. ProfileSwitch(launch.Profile), "-NoExit", "-EncodedCommand", EncodedCommand.Encode(launch.Script),
        ];

        return EveryOneEscaped(arguments);
    }

    /// <summary>
    /// A fresh tab in the Cader profile, which runs the console and fixes no title or colour, so the console sets its own
    /// (an explicit <c>--tabColor</c> or <c>--suppressApplicationTitle</c> would block them).
    /// </summary>
    public static IReadOnlyList<string> ForConsoleProfileTab(FolderPath startingDirectory) =>
        EveryOneEscaped(["-w", "0", "new-tab", "--profile", TerminalProfiles.ConsoleProfileName, "--startingDirectory", startingDirectory.Value]);

    /// <summary>A fresh tab in the default profile running the console by its full path, with no title or colour of its own, so the console sets them.</summary>
    public static IReadOnlyList<string> ForConsoleTab(string consoleExecutable, FolderPath startingDirectory) =>
        EveryOneEscaped(["-w", "0", "new-tab", "--startingDirectory", startingDirectory.Value, consoleExecutable]);

    /// <summary><see href="https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_pwsh">-NoProfile</see> when the tab skips the user's profile, nothing when it runs it.</summary>
    private static string[] ProfileSwitch(TabProfile profile) => profile switch
    {
        TabProfile.Run => [],
        TabProfile.Skip => ["-NoProfile"],
    };

    private static IReadOnlyList<string> EveryOneEscaped(IReadOnlyList<string> arguments) => [.. arguments.Select(Escaped)];

    /// <summary>wt.exe reads <c>\;</c> as a literal semicolon and leaves every other backslash as it is.</summary>
    private static string Escaped(string argument) => argument.Replace(";", @"\;", StringComparison.Ordinal);
}