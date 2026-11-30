using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.TerminalSetup;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// Reads the setup the Config tab shows, through InstalledCopies and the ports that already read it for <c>cader setup-terminal</c> and the
/// update check; a piece whose read fails is unreadable on its own, and never stops the others.
/// </summary>
public sealed class SetupFactsReader(ITerminalFragment fragment, ITerminalSettings terminalSettings, IClaudeSettings claude, IUpdateCheckRecords updateChecks, IDiagnosticLogFiles logFiles, ClaudeFolder claudeFolder, InstalledCopies copies, PullRequestTools tools, string settingsFile, DiagnosticLog log)
{
    private static readonly CodeName This = CodeName.For(typeof(SetupFactsReader));

    public async Task<SetupFacts> ReadAsync(CancellationToken cancellationToken)
    {
        return new SetupFacts(
            await Guarded(() => Task.FromResult<SetupState>(copies.Read())),
            new SetupState.At(settingsFile),
            new SetupState.Folder(claudeFolder),
            new SetupState.LogFile(logFiles.Read()),
            await Guarded(() => TerminalProfilesAsync(cancellationToken)),
            await Guarded(() => ClaudeBellAsync(cancellationToken)),
            Located(tools.GitHub),
            Located(tools.Azure),
            await Guarded(LastUpdateCheckAsync));
    }

    private static SetupState Located(ProgramLocation program) => program switch
    {
        ProgramLocation.Found found => new SetupState.At(found.Path),
        ProgramLocation.Missing => new SetupState.NotFound(),
    };

    private Task<SetupState> Guarded(Func<Task<SetupState>> read) => Attempt.RunAsync(log, FailureSite.Load, This, read, exception => exception is IOException or UnauthorizedAccessException, _ => new SetupState.Unreadable());

    private async Task<SetupState> TerminalProfilesAsync(CancellationToken cancellationToken)
    {
        if (!fragment.Exists)
        {
            return new SetupState.NotSetUp();
        }

        return HiddenTerminalProfiles.Of(await terminalSettings.ReadAsync(cancellationToken)).Count > 0
            ? new SetupState.HiddenByTerminal(fragment.Location)
            : new SetupState.At(fragment.Location);
    }

    private async Task<SetupState> ClaudeBellAsync(CancellationToken cancellationToken)
    {
        return await claude.ReadNotificationChannelAsync(cancellationToken) switch
        {
            NotificationChannelState.Configured { Value: NotificationChannelState.TerminalBell } => new SetupState.Enabled(),
            NotificationChannelState.Configured other => new SetupState.OtherChannel(other.Value),
            NotificationChannelState.Unreadable => new SetupState.Unreadable(),
            NotificationChannelState.Missing or NotificationChannelState.Unset => new SetupState.NotSetUp(),
        };
    }

    private async Task<SetupState> LastUpdateCheckAsync()
    {
        return await updateChecks.ReadUpdateCheckAsync() switch
        {
            UpdateCheckRecord.Checked last => new SetupState.Checked(last.CheckedAt, last.Newest),
            UpdateCheckRecord.Never => new SetupState.Never(),
        };
    }
}