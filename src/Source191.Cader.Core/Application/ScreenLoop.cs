using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Ports;
using System.Diagnostics;

namespace Source191.Cader.Application;

/// <summary>
/// The console session: labels the console's own tab, then runs the console screen until it quits, handing it the What's new
/// dialog of a first start after an update to show before any key is read. Nothing else leaves the screen: a session
/// opens in a tab of its own, so the console never hands its terminal to a child. The update watch starts on a pool
/// thread before the run, is never awaited and ends as the screen quits; a failure in it, or in deciding What's new, is only
/// recorded in the diagnostic log.
/// </summary>
public sealed class ScreenLoop(
    IConsoleScreen screen,
    OwnTab ownTab,
    ITerminalConsole console,
    UpdateWatch updates,
    WhatsNewOnStart whatsNew,
    DiagnosticLog log)
{
    /// <summary>The update watch started by <see cref="RunAsync"/>, which ends once the screen has quit and its first check is done, and never faults (it ends cancelled with the console's token); tests await it instead of a delay.</summary>
    public Task UpdateCheckTask { get; private set; } = Task.CompletedTask;

    public async Task<int> RunAsync(int processId, CancellationToken cancellationToken)
    {
        ShowOwnTab(await ownTab.ClaimAsync(processId));
        using CancellationTokenSource closing = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationToken untilClosing = closing.Token;
        UpdateCheckTask = Task.Run(() => updates.RunAsync(untilClosing, cancellationToken), cancellationToken);

        WhatsNewAtStart opening = await WhatsNewAsync();

        ConsoleExit exit;
        try
        {
            exit = screen.Run(ConsoleState.Empty, opening);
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

    private async Task<WhatsNewAtStart> WhatsNewAsync()
    {
        try
        {
            return await whatsNew.DecideAsync();
        }
        catch (Exception exception)
        {
            log.Record(new Failed(FailureSite.WhatsNew, CodeName.For(typeof(WhatsNewOnStart)), ExceptionSummary.From(exception)));
            return WhatsNewAtStart.Nothing;
        }
    }
}