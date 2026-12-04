using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Ports;
using System.Diagnostics;

namespace Source191.Cader.Application;

/// <summary>
/// The console session: labels the console's own tab, then runs the console screen until it quits. Nothing else leaves
/// the screen: a session opens in a tab of its own, so the console never hands its terminal to a child. Two jobs start on
/// pool threads before the run, are never awaited and end as the screen quits: the update watch, and the start, which reads
/// the installed notes for the update key and announces an update made outside Cader. A failure in either is only recorded
/// in the diagnostic log, so nothing holds the screen back.
/// </summary>
public sealed class ScreenLoop(
    IConsoleScreen screen,
    OwnTab ownTab,
    ITerminalConsole console,
    UpdateWatch updates,
    WhatsNewOnStart whatsNew,
    PackagedNotes packaged,
    Announcements announcements,
    DiagnosticLog log)
{
    /// <summary>The update watch started by <see cref="RunAsync"/>, which ends once the screen has quit and its first check is done, and never faults (it ends cancelled with the console's token); tests await it instead of a delay.</summary>
    public Task UpdateCheckTask { get; private set; } = Task.CompletedTask;

    /// <summary>The start's read of the notes and its announcement, started by <see cref="RunAsync"/>; it never faults, and tests await it.</summary>
    public Task StartTask { get; private set; } = Task.CompletedTask;

    public async Task<int> RunAsync(int processId, CancellationToken cancellationToken)
    {
        ShowOwnTab(await ownTab.ClaimAsync(processId));
        using CancellationTokenSource closing = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationToken untilClosing = closing.Token;
        UpdateCheckTask = Task.Run(() => updates.RunAsync(untilClosing, cancellationToken), cancellationToken);
        StartTask = Task.Run(AnnounceStartAsync, CancellationToken.None);

        ConsoleExit exit;
        try
        {
            exit = screen.Run(ConsoleState.Empty);
        }
        finally
        {
            await closing.CancelAsync();
        }

        if (exit.Effect is not Quit)
        {
            throw new UnreachableException($"Only quit leaves the console, but {exit.Effect.GetType().Name} did.");
        }

        console.ClearOwnTab();

        return 0;
    }

    private void ShowOwnTab(OwnTabClaim claim)
    {
        switch (claim)
        {
            case OwnTabClaim.Claimed claimed:
                console.ShowOwnTab(claimed.Colour);
                break;
            case OwnTabClaim.Unregistered:
                console.ShowOwnTab();
                break;
            default:
                throw new UnreachableException();
        }
    }

    /// <summary>Reads the notes once for the update key, then has the console say an update was made outside Cader, if it was.</summary>
    private async Task AnnounceStartAsync()
    {
        try
        {
            await packaged.LoadAsync();
            if (await whatsNew.DecideAsync() is StatusMessage.UpdatedTo updated)
            {
                announcements.Announce(updated);
            }
        }
        catch (Exception exception)
        {
            log.Record(new Failed(FailureSite.WhatsNew, CodeName.For(typeof(WhatsNewOnStart)), ExceptionSummary.From(exception)));
        }
    }
}
