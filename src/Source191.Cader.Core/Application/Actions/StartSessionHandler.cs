using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;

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
            LaunchOutcome.Started started => new StartSessionOutcome.StartedAndOpened(effect.Plan.Name.Value, started.JobId, await OpenTabAsync(effect.Plan, started, cancellationToken), started.Update),
            LaunchOutcome.WorkspaceNotTrusted => new StartSessionOutcome.NotTrusted(effect.Plan.Name.Value, effect.Plan.Repository.Path),
            LaunchOutcome.Failed failed => new StartSessionOutcome.Failed(failed.Message),
        };
    }

    /// <summary>From the plan and the job id alone, so the tab opens whether or not the supervisor lists the job yet.</summary>
    private Task<OpenTabOutcome> OpenTabAsync(LaunchPlan plan, LaunchOutcome.Started started, CancellationToken cancellationToken)
    {
        progress.Report(started.Steps.Step(LaunchStage.OpeningTab));

        return tabs.OpenStartedAsync(started.JobId, plan.Name, plan.Directory, cancellationToken);
    }
}