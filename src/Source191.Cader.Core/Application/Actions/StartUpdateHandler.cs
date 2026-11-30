using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Actions;

/// <summary>
/// Opens the update tab for how this copy was installed: a running cader.exe locks its own files, so the update runs in a
/// tab that waits for this process to exit first. A winget install upgrades with winget (<see cref="TabScripts.Update"/>), a
/// script install runs the <c>install.ps1</c> beside the program, read from the disc as the key is pressed
/// (<see cref="TabScripts.ScriptUpdate"/>). Without the program or script it needs, and for a hand install or a local build,
/// no tab opens and the console stays.
/// </summary>
public sealed class StartUpdateHandler(IWindowsTerminal terminal, IFolders folders, TabScripts scripts, OwnProcess own) : IEffectHandler<StartUpdate>
{
    /// <summary>The script a script install updates with, beside the program.</summary>
    public const string InstallScript = "install.ps1";

    public async Task<Outcome> HandleAsync(StartUpdate effect, CancellationToken cancellationToken)
    {
        string newest = effect.Newest.ToString();

        return own.Kind switch
        {
            InstallKind.Winget => await WingetAsync(newest, cancellationToken),
            InstallKind.Script => await ScriptAsync(newest, cancellationToken),
            InstallKind.ByHand => new UpdateByHandOutcome(newest),
            InstallKind.LocalBuild => new UpdateByHandOutcome(newest),
        };
    }

    private async Task<Outcome> WingetAsync(string newest, CancellationToken cancellationToken)
    {
        if (own.Winget is not ProgramLocation.Found winget)
        {
            return new WingetMissingOutcome(newest);
        }

        await terminal.OpenTabAsync(scripts.Update(own.ProcessId, own.Home, winget.Path, terminal), cancellationToken);

        return new UpdateStartedOutcome(newest);
    }

    private async Task<Outcome> ScriptAsync(string newest, CancellationToken cancellationToken)
    {
        string installScript = Path.Combine(own.Program.Value, InstallScript);
        if (own.PowerShell is not ProgramLocation.Found powerShell || !folders.FileExists(installScript))
        {
            return new UpdateByHandOutcome(newest);
        }

        await terminal.OpenTabAsync(scripts.ScriptUpdate(own.ProcessId, own.Home, powerShell.Path, installScript, prerelease: own.Channel is UpdateChannel.Preview, terminal), cancellationToken);

        return new UpdateStartedOutcome(newest);
    }
}