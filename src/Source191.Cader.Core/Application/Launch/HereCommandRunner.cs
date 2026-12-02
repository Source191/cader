using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Launch;

/// <summary>
/// <c>cader here</c> from start to finish: plan from the name, prompt and description the command line parsed, start the supervised session in the folder,
/// attach in this tab, and exit 0 after a detach, 1 when the start failed, 2 for a refused name, prompt or description (any <see cref="LaunchProblem"/>).
/// <c>start-draft</c> does the same from a launch draft, in the draft's directory, and forgets the draft once its session has started.
/// </summary>
public sealed class HereCommandRunner(LaunchService launches, LaunchDrafts drafts, TerminalEffects effects, ITerminalConsole console, TextWriter output, TextWriter error)
{
    public async Task<int> RunAsync(string directory, HereName name, string prompt, string description, CancellationToken cancellationToken)
    {
        return HereCommand.Plan(directory, name, prompt, description) switch
        {
            LaunchPlanResult.Planned planned => await LaunchAsync(planned.Plan, directory, new SavedDraft.NotSaved(), cancellationToken),
            LaunchPlanResult.Refused refused => await RefuseAsync(refused.Problem),
        };
    }

    /// <summary>The trust tab's last step: the draft's id as the command line gave it; one that is not a draft's, or a draft used or discarded meanwhile, is gone.</summary>
    public async Task<int> RunDraftAsync(string draftText, CancellationToken cancellationToken)
    {
        DraftLookup lookup = DraftId.TryParse(draftText, out DraftId? id) ? await drafts.FindAsync(id) : new DraftLookup.Gone();

        return lookup switch
        {
            DraftLookup.Found found => await RunDraftAsync(found.Draft, cancellationToken),
            DraftLookup.Gone => await GoneAsync(),
        };
    }

    private async Task<int> RunDraftAsync(LaunchDraft draft, CancellationToken cancellationToken)
    {
        string directory = draft.Directory.Value;

        return HereCommand.Plan(directory, new HereName.Typed(draft.Name), draft.Prompt, draft.Description) switch
        {
            LaunchPlanResult.Planned planned => await LaunchAsync(planned.Plan, directory, new SavedDraft.Saved(draft.Id), cancellationToken),
            LaunchPlanResult.Refused refused => await RefuseAsync(refused.Problem),
        };
    }

    private async Task<int> LaunchAsync(LaunchPlan plan, string directory, SavedDraft draft, CancellationToken cancellationToken)
    {
        LaunchOutcome outcome = await launches.LaunchAsync(plan, cancellationToken);
        string said = Wording.Here(outcome, plan.Name.Value, directory);

        return outcome switch
        {
            LaunchOutcome.Started started => await AttachAsync(said, started.JobId, draft, cancellationToken),
            LaunchOutcome.WorkspaceNotTrusted or LaunchOutcome.Failed => await NotStartedAsync(said),
        };
    }

    /// <summary>Listed yet or not, the session is attached to in this tab, once its draft, if any, is forgotten.</summary>
    private async Task<int> AttachAsync(string said, JobId jobId, SavedDraft draft, CancellationToken cancellationToken)
    {
        if (draft is SavedDraft.Saved saved)
        {
            await drafts.ForgetAsync(saved.Id);
        }

        await output.WriteLineAsync(said, cancellationToken);
        try
        {
            await effects.RunAsync(new AttachToSession(jobId), cancellationToken);
        }
        finally
        {
            console.RecoverAfterChild();
        }

        return 0;
    }

    /// <summary>Not trusted or failed: Wording says which.</summary>
    private async Task<int> NotStartedAsync(string said)
    {
        await error.WriteLineAsync(said);
        return 1;
    }

    private async Task<int> RefuseAsync(LaunchProblem problem)
    {
        await error.WriteLineAsync(Wording.Describe(problem));
        return 2;
    }

    private async Task<int> GoneAsync()
    {
        await error.WriteLineAsync(Wording.DraftGone);
        return 1;
    }
}
