using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Actions;

/// <summary>
/// Starts the session the launch wizard planned, from either view, and opens the new session's tab; when the workspace
/// is not trusted it opens nothing and names the repository to trust. The console's timed and heard refreshes are held for the
/// whole of it, released however it ends, so the launch never competes with Cader's own scans.
/// </summary>
public sealed class StartSessionHandler(LaunchService service, OpenTabHandler tabs, IProgress<LaunchStep> progress, LaunchHold hold)
    : IEffectHandler<StartSession>
{
    public async Task<Outcome> HandleAsync(StartSession effect, CancellationToken cancellationToken)
    {
        using IDisposable held = hold.Hold();
        // An earlier launch's last step would otherwise decorate a retry under the same name until its own first step.
        progress.Report(LaunchStep.None);
        LaunchOutcome outcome = await service.LaunchAsync(effect.Plan, cancellationToken);

        return outcome switch
        {
            LaunchOutcome.Started started => await OpenTabAsync(effect.Plan, started, cancellationToken),
            LaunchOutcome.WorkspaceNotTrusted => new StartSessionOutcome.NotTrusted(effect.Plan.Name.Value, effect.Plan.Repository.Path),
            LaunchOutcome.Failed failed => new StartSessionOutcome.Failed(failed.Message),
        };
    }

    /// <summary>
    /// From the plan and the job id alone, so the tab opens whether or not the supervisor lists the job yet. A refused tab
    /// leaves the session running, so the outcome says it started, and a retry opens its tab rather than a second session.
    /// </summary>
    private async Task<StartSessionOutcome> OpenTabAsync(LaunchPlan plan, LaunchOutcome.Started started, CancellationToken cancellationToken)
    {
        progress.Report(started.Steps.Step(LaunchStage.OpeningTab));
        try
        {
            OpenTabOutcome tab = await tabs.OpenStartedAsync(started.JobId, plan.Name, plan.Directory, cancellationToken);

            return new StartSessionOutcome.StartedAndOpened(plan.Name.Value, started.JobId, tab, started.Update);
        }
        catch (TerminalException)
        {
            return new StartSessionOutcome.StartedWithoutATab(plan.Name.Value, started.JobId, started.Update);
        }
    }
}