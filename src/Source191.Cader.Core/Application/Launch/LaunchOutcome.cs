using Source191.Cader.Domain;

namespace Source191.Cader.Application.Launch;

/// <summary>What carrying out a launch plan came to.</summary>
public abstract record LaunchOutcome
{
    /// <summary>
    /// The session started under this job id, listed by the supervisor yet or not; <paramref name="Update"/> says whether
    /// its base was brought up to date first, and <paramref name="Steps"/> are the launch's, so opening its tab is numbered as its last.
    /// </summary>
    public sealed record Started(JobId JobId, BaseUpdate Update, LaunchSteps Steps) : LaunchOutcome;

    /// <summary>The folder's repository has not been trusted interactively yet.</summary>
    public sealed record WorkspaceNotTrusted : LaunchOutcome;

    /// <summary>Git could not create the worktree, the file system refused the include copy or the record of the worktree, or the CLI could not start the session; the message says why.</summary>
    public sealed record Failed(string Message) : LaunchOutcome;
}
