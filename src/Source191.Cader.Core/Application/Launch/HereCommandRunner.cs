using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Launch;

/// <summary>
/// <c>cader here</c> from start to finish: plan from the name and description the command line parsed, start the supervised session in the folder,
/// attach in this tab, and exit 0 after a detach, 1 when the start failed, 2 for a refused name or description (any <see cref="LaunchProblem"/>).
/// </summary>
public sealed class HereCommandRunner(LaunchService launches, TerminalEffects effects, ITerminalConsole console, TextWriter output, TextWriter error)
{
    public async Task<int> RunAsync(string directory, HereName name, string description, CancellationToken cancellationToken)
    {
        return HereCommand.Plan(directory, name, description) switch
        {
            LaunchPlanResult.Planned planned => await LaunchAsync(planned.Plan, directory, cancellationToken),
            LaunchPlanResult.Refused refused => await RefuseAsync(refused.Problem),
        };
    }

    private async Task<int> LaunchAsync(LaunchPlan plan, string directory, CancellationToken cancellationToken)
    {
        LaunchOutcome outcome = await launches.LaunchAsync(plan, cancellationToken);
        string said = Wording.Here(outcome, plan.Name.Value, directory);

        return outcome switch
        {
            LaunchOutcome.Started started => await AttachAsync(said, started.JobId, cancellationToken),
            LaunchOutcome.WorkspaceNotTrusted or LaunchOutcome.Failed => await NotStartedAsync(said),
        };
    }

    /// <summary>Listed yet or not, the session is attached to in this tab.</summary>
    private async Task<int> AttachAsync(string said, JobId jobId, CancellationToken cancellationToken)
    {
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
}