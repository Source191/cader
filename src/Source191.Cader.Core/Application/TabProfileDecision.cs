using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// The PowerShell profile setting, decided once as the console starts for a config.json that does not name it: on when an
/// earlier run is recorded, so an install used before keeps its profile in session tabs, off for a new install. It is saved
/// either way, as the next start finds this one recorded, so it runs before <see cref="WhatsNewOnStart"/> records the run.
/// A file that is there but cannot be read is left as it is; a failed save is recorded and the console starts.
/// </summary>
public sealed class TabProfileDecision(IUserConfig store, ILastRunVersion lastRun, CurrentSettings settings, DiagnosticLog log)
{
    /// <summary>Whether the setting was decided and saved now.</summary>
    public Task<bool> DecideAsync() => Attempt.RunAsync(
        log,
        FailureSite.TabProfileDecision,
        CodeName.For(typeof(IUserConfig)),
        DecideOrThrowAsync,
        failure => failure is IOException or UnauthorizedAccessException,
        _ => false);

    private async Task<bool> DecideOrThrowAsync()
    {
        if ((await store.ReadConfigAsync()).RunPowerShellProfile is not null || await store.ConfigUnreadableAsync())
        {
            return false;
        }

        bool ranBefore = await lastRun.ReadLastRunAsync() is LastRun.Ran;
        await settings.UpdateAsync(current => current.WithPowerShellProfile(ranBefore));

        return true;
    }
}
