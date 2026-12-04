using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// Whether the first start of a new version says it was updated: only a released (never a prerelease) version higher than
/// the released version that last ran, and only when the notes inside the installed tool can be read, as the update key
/// shows them. The running version is recorded whenever it differs from the one recorded, so it is said once and a first
/// ever start says nothing; Update now records the version it updates to, so an update made with the key says nothing
/// either. A development build neither reads nor records.
/// </summary>
public sealed class WhatsNewOnStart(ToolVersion running, ILastRunVersion lastRun, PackagedNotes packaged)
{
    public async Task<StatusMessage> DecideAsync()
    {
        if (!ReleaseVersion.TryParse(running.Text, out ReleaseVersion? current) || current.IsPrerelease)
        {
            return StatusMessage.None;
        }

        LastRun last = await lastRun.ReadLastRunAsync();
        if (last is LastRun.Ran same && same.Version == current)
        {
            return StatusMessage.None;
        }

        await lastRun.WriteLastRunAsync(current);

        return last is LastRun.Ran earlier && current.IsHigherThan(earlier.Version) ? await UpdatedSinceAsync(earlier.Version, current) : StatusMessage.None;
    }

    private async Task<StatusMessage> UpdatedSinceAsync(ReleaseVersion earlier, ReleaseVersion current)
    {
        ReleaseNotes notes = await packaged.LoadAsync();

        return notes.Between(earlier, current).Count == 0 ? StatusMessage.None : new StatusMessage.UpdatedTo(current);
    }
}
