using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// Every tab the console opens, built in one place: the script it runs, its title, folder and colour. Values reach the
/// script only through <see cref="PowerShellScript.Quote"/>, and the two executable paths live here, nowhere else.
/// </summary>
public sealed class TabScripts(string claudeExecutable, string consoleExecutable)
{
    private static readonly TabColour TrustColour = TabPalette.Green;

    /// <summary>The last palette colour, so a plain shell never looks like a session.</summary>
    private static readonly TabColour ShellColour = TabPalette.Last;

    /// <summary>The winget package, exactly, from the winget source alone: the package the check followed.</summary>
    private static readonly string[] WingetPackage = ["--id", UpdateCheck.PackageId, "--exact", "--source", UpdateCheck.Source];

    /// <summary>
    /// A session's tab: the shell claims the registration with its own $PID (so it outlives the short-lived claim-tab
    /// process), clears what the profile printed, then attaches full screen. A detach, a stop or a removal ends the attach
    /// with 0 (measured with CLI 2.1.312), so the shell exits and Windows Terminal closes the tab; a failed attach keeps the prompt.
    /// Everything it needs is known once Claude Code answers a start with the job id, so a new session needs no listing first.
    /// </summary>
    public TabLaunch Attach(JobId job, ListedName name, FolderPath directory, TabRegistration registration) => new(
        Wording.Name(name),
        registration.Colour,
        directory,
        string.Join('\n',
            $"{PowerShellScript.Invoke(consoleExecutable, ["claim-tab", registration.Id.ToString("N")])} $PID",
            "Clear-Host",
            PowerShellScript.Invoke(claudeExecutable, ["attach", job.Value]),
            "if ($LASTEXITCODE -eq 0) { exit }"));

    /// <summary>
    /// A Claude tab in an untrusted folder, when the launch's draft could not be saved, so the trust prompt can be accepted
    /// interactively and the launch retried from the console. Claude Code is given <c>/exit</c> as its opening prompt, so it
    /// leaves by itself once the trust prompt is answered. The folder name is user text, so the whole message is one quoted
    /// value, never script source.
    /// </summary>
    public TabLaunch Trust(FolderPath directory) => new(
        Wording.TrustTabTitle(directory.Name),
        TrustColour,
        directory,
        string.Join('\n',
            $"Write-Host {PowerShellScript.Quote(Wording.TrustTabMessage(directory.Name))} -ForegroundColor Cyan",
            ExitOnceTrusted()));

    /// <summary>
    /// The session's own tab in an untrusted folder, titled with its name and in the colour a new session tab would get
    /// (Windows Terminal keeps both, as the tab is opened with them fixed): Claude Code shows the trust prompt and leaves by
    /// itself once it is answered, then the tab starts the session from the draft and attaches, closing after a detach as a
    /// session's tab does. Only the draft's id is in the script, so a long prompt never reaches the command line.
    /// </summary>
    public TabLaunch TrustThenStart(FolderPath directory, SessionName name, DraftId draft, TabColour colour) => new(
        Wording.Name(new ListedName.Named(name)),
        colour,
        directory,
        string.Join('\n',
            $"Write-Host {PowerShellScript.Quote(Wording.TrustTabStartsTheDraft(directory.Name, name.Value))} -ForegroundColor Cyan",
            ExitOnceTrusted(),
            PowerShellScript.Invoke(consoleExecutable, ["start-draft", draft.Value]),
            "if ($LASTEXITCODE -eq 0) { exit }"));

    /// <summary>
    /// The update tab: waits for the console that opened it to exit (a running cader.exe locks its files), upgrades the
    /// winget package from the winget source alone (the one the check followed), then, only when the upgrade succeeded, opens
    /// the console in a fresh tab and closes; otherwise winget's output stays on screen with a hint.
    /// </summary>
    public TabLaunch Update(int ownProcessId, FolderPath startingDirectory, string winget, IWindowsTerminal terminal) => new(
        Wording.UpdateTabTitle,
        ShellColour,
        startingDirectory,
        string.Join('\n',
            WaitFor(ownProcessId),
            PowerShellScript.Invoke(winget, ["upgrade", .. WingetPackage]),
            $"if ($LASTEXITCODE -eq 0) {{ {ReopenConsole(startingDirectory, terminal)} }} else {{ Write-Host {PowerShellScript.Quote(Wording.WingetUpdateFailedHint)} -ForegroundColor Yellow }}"));

    /// <summary>
    /// A script install's update tab: waits for the console that opened it to exit, copies the <c>install.ps1</c> installed
    /// beside the program to a new temporary file (the install replaces the folder it sits in), runs the copy with PowerShell 7
    /// by its full path, skipping the prerequisites a running Cader already had and, on the preview channel, keeping to
    /// previews, removes the copy, then, only when the script succeeded, opens the console in a fresh tab and closes;
    /// otherwise the script's sentence stays on screen with a hint. The script's text is never read here, and every path is
    /// a quoted value.
    /// </summary>
    public TabLaunch ScriptUpdate(int ownProcessId, FolderPath startingDirectory, string powerShell, string installScript, bool prerelease, IWindowsTerminal terminal) => new(
        Wording.UpdateTabTitle,
        ShellColour,
        startingDirectory,
        string.Join('\n',
            WaitFor(ownProcessId),
            "$installer = Join-Path ([IO.Path]::GetTempPath()) ('cader-install-' + [Guid]::NewGuid().ToString('N') + '.ps1')",
            $"Copy-Item -LiteralPath {PowerShellScript.Quote(installScript)} -Destination $installer",
            $"{PowerShellScript.Invoke(powerShell, ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File"])} $installer {string.Join(' ', ScriptFlags(prerelease).Select(PowerShellScript.Quote))}",
            "$installed = $LASTEXITCODE",
            "Remove-Item -LiteralPath $installer -ErrorAction SilentlyContinue",
            $"if ($installed -eq 0) {{ {ReopenConsole(startingDirectory, terminal)} }} else {{ Write-Host {PowerShellScript.Quote(Wording.ScriptUpdateFailedHint)} -ForegroundColor Yellow }}"));

    /// <summary>A plain PowerShell tab in a worktree.</summary>
    public static TabLaunch Shell(FolderPath worktree) => new(worktree.Name, ShellColour, worktree, "Clear-Host");

    /// <summary>
    /// The new console in a fresh tab, which sets its own title and colour (this tab's fixed ones would block them), then
    /// this tab's shell exits so the tab closes. wt.exe is a windowed program, so PowerShell starts it without waiting.
    /// </summary>
    private string ReopenConsole(FolderPath startingDirectory, IWindowsTerminal terminal)
    {
        WindowsTerminalCall call = terminal.ConsoleTab(consoleExecutable, startingDirectory);

        return $"{PowerShellScript.Invoke(call.Executable, call.Arguments)}; exit";
    }

    /// <summary>Claude Code with <c>/exit</c> as its opening prompt, which it runs only once the trust prompt is accepted; declining ends it too.</summary>
    private string ExitOnceTrusted() => PowerShellScript.Invoke(claudeExecutable, ["/exit"]);

    private static string[] ScriptFlags(bool prerelease) => prerelease ? ["-SkipPrerequisites", "-Prerelease"] : ["-SkipPrerequisites"];

    private static string WaitFor(int processId) =>
        $"Wait-Process -Id {PowerShellScript.Quote(processId.ToString(System.Globalization.CultureInfo.InvariantCulture))} -ErrorAction SilentlyContinue";
}