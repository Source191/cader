using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>
/// Checks for a newer release as the console opens and then, every hour while it stays open, whenever a day has passed since
/// the recorded check. A check that fails is only recorded in the diagnostic log, and the next hour tries again.
/// </summary>
public sealed class UpdateWatch(UpdateCheck updates, TimeProvider clock, DiagnosticLog log)
{
    /// <summary>Ends when <paramref name="closing"/> is cancelled, after the first check; cancelled with <paramref name="cancellationToken"/> during that check.</summary>
    public async Task RunAsync(CancellationToken closing, CancellationToken cancellationToken)
    {
        await CheckAsync(cancellationToken);

        using PeriodicTimer timer = new(RefreshTimes.UpdateDue, clock);
        try
        {
            while (await timer.WaitForNextTickAsync(closing))
            {
                await CheckAsync(closing);
            }
        }
        catch (OperationCanceledException) when (closing.IsCancellationRequested)
        {
            // The console is closing, which is how the watch ends.
        }
    }

    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await updates.RunAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            log.Record(new Failed(FailureSite.UpdateCheck, CodeName.For(typeof(UpdateCheck)), ExceptionSummary.From(exception)));
        }
    }
}