using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Actions;

/// <summary>
/// Updates this copy for how it was installed. A running cader.exe locks its own files, so the update runs in a tab that
/// waits for this process to exit first: a winget install upgrades with winget (<see cref="TabScripts.Update"/>), a script
/// install runs the <c>install.ps1</c> beside the program, read from the disc as the key is pressed
/// (<see cref="TabScripts.ScriptUpdate"/>). Once its tab is open a stable release is recorded as the last run, as its notes
/// were shown before the update, so its first start says nothing. A copy that cannot update itself (a hand install, or a
/// script install without its script or PowerShell 7) opens the newest release's page instead; a local build opens nothing.
/// </summary>
public sealed class StartUpdateHandler(IWindowsTerminal terminal, IDesktop desktop, IFolders folders, ILastRunVersion lastRun, TabScripts scripts, OwnProcess own)
    : IEffectHandler<StartUpdate>
{
    /// <summary>The script a script install updates with, beside the program.</summary>
    public const string InstallScript = "install.ps1";

    public async Task<Outcome> HandleAsync(StartUpdate effect, CancellationToken cancellationToken) => own.Kind switch
    {
        InstallKind.Winget => await WingetAsync(effect, cancellationToken),
        InstallKind.Script => await ScriptAsync(effect, cancellationToken),
        InstallKind.ByHand => await ReleasePageAsync(effect.Newest, cancellationToken),
        InstallKind.LocalBuild => new UpdateByHandOutcome.LocalBuild(),
    };

    private async Task<Outcome> WingetAsync(StartUpdate effect, CancellationToken cancellationToken)
    {
        if (own.Winget is not ProgramLocation.Found winget)
        {
            return new WingetMissingOutcome(effect.Newest);
        }

        return await OpenTabAsync(scripts.Update(own.ProcessId, effect.Current, effect.Newest, own.Home, winget.Path, terminal), effect.Newest, cancellationToken);
    }

    private async Task<Outcome> ScriptAsync(StartUpdate effect, CancellationToken cancellationToken)
    {
        string installScript = Path.Combine(own.Program.Value, InstallScript);
        if (own.PowerShell is not ProgramLocation.Found powerShell || !folders.FileExists(installScript))
        {
            return await ReleasePageAsync(effect.Newest, cancellationToken);
        }

        TabLaunch tab = scripts.ScriptUpdate(own.ProcessId, effect.Current, effect.Newest, own.Home, powerShell.Path, installScript, prerelease: own.Channel is UpdateChannel.Preview, terminal);

        return await OpenTabAsync(tab, effect.Newest, cancellationToken);
    }

    private async Task<Outcome> OpenTabAsync(TabLaunch tab, ReleaseVersion newest, CancellationToken cancellationToken)
    {
        await terminal.OpenTabAsync(tab, cancellationToken);
        if (!newest.IsPrerelease)
        {
            await lastRun.WriteLastRunAsync(newest);
        }

        return new UpdateStartedOutcome(newest.ToString());
    }

    private async Task<Outcome> ReleasePageAsync(ReleaseVersion newest, CancellationToken cancellationToken)
    {
        try
        {
            await desktop.OpenAsync(ReleasePage.For(newest).AbsoluteUri, cancellationToken);
        }
        catch (ProgramNotStartedException failed)
        {
            return new UpdateByHandOutcome.NotOpened(newest.ToString(), failed.Reason);
        }

        return new UpdateByHandOutcome.Opened(newest.ToString());
    }
}
