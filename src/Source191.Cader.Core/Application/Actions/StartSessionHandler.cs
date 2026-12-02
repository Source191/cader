using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Actions;

/// <summary>
/// Starts the session the launch wizard planned, from either view, and opens the new session's tab; when the workspace
/// is not trusted it opens a Claude tab there so the trust prompt can be accepted, which then starts the session from its
/// draft. What the wizard held is saved as a draft before anything else and forgotten only once the session has started,
/// so no failure loses it. The console's timed and heard refreshes are held for the whole of it, released however it
/// ends, so the launch never competes with Cader's own scans.
/// </summary>
public sealed class StartSessionHandler(LaunchService service, LaunchDrafts drafts, OpenTabHandler tabs, IWindowsTerminal terminal, TabScripts scripts, IProgress<LaunchStep> progress, LaunchHold hold)
    : IEffectHandler<StartSession>
{
    public async Task<Outcome> HandleAsync(StartSession effect, CancellationToken cancellationToken)
    {
        using IDisposable held = hold.Hold();
        // An earlier launch's last step would otherwise decorate a retry under the same name until its own first step.
        progress.Report(LaunchStep.None);
        SavedDraft draft = await drafts.SaveAsync(effect.Plan);
        LaunchOutcome outcome = await service.LaunchAsync(effect.Plan, cancellationToken);

        return outcome switch
        {
            LaunchOutcome.Started started => await StartedAsync(effect.Plan, started, draft, cancellationToken),
            LaunchOutcome.WorkspaceNotTrusted => await OpenTrustTabAsync(effect.Plan, draft, cancellationToken),
            LaunchOutcome.Failed failed => new StartSessionOutcome.Failed(failed.Message, draft),
        };
    }

    private async Task<StartSessionOutcome> StartedAsync(LaunchPlan plan, LaunchOutcome.Started started, SavedDraft draft, CancellationToken cancellationToken)
    {
        if (draft is SavedDraft.Saved saved)
        {
            await drafts.ForgetAsync(saved.Id);
        }

        return new StartSessionOutcome.StartedAndOpened(plan.Name.Value, started.JobId, await OpenTabAsync(plan, started, cancellationToken), started.Update);
    }

    /// <summary>From the plan and the job id alone, so the tab opens whether or not the supervisor lists the job yet.</summary>
    private Task<OpenTabOutcome> OpenTabAsync(LaunchPlan plan, LaunchOutcome.Started started, CancellationToken cancellationToken)
    {
        progress.Report(started.Steps.Step(LaunchStage.OpeningTab));

        return tabs.OpenStartedAsync(started.JobId, plan.Name, plan.Directory, cancellationToken);
    }

    /// <summary>With a saved draft the tab is the session's from the start, in its name and the colour a new session tab would get; without one it is the green trust tab.</summary>
    private async Task<StartSessionOutcome> OpenTrustTabAsync(LaunchPlan plan, SavedDraft draft, CancellationToken cancellationToken)
    {
        TabLaunch tab = draft switch
        {
            SavedDraft.Saved saved => scripts.TrustThenStart(plan.Directory, plan.Name, saved.Id, await tabs.ColourForNewTabAsync()),
            SavedDraft.NotSaved => scripts.Trust(plan.Directory),
        };
        await terminal.OpenTabAsync(tab, cancellationToken);

        return new StartSessionOutcome.NotTrusted(plan.Directory, plan.Name.Value, draft);
    }
}