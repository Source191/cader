namespace Source191.Cader.Domain;

/// <summary>The thresholds behind a tidy-up verdict: how long a finished line is left alone, and which ignored files are build output nobody loses.</summary>
public static class TidyRules
{
    /// <summary>How long after its last commit or merge a line counts as finished recently.</summary>
    public static readonly TimeSpan FinishedFor = TimeSpan.FromHours(24);

    private static readonly string[] BuildOutput = ["bin", "obj", ".vs", "TestResults"];

    /// <summary>How many of git's ignored files, as repository-relative paths with forward slashes, lie outside every build output folder.</summary>
    public static int OutsideBuildOutput(IEnumerable<string> ignored) => ignored.Count(path => !path.Split('/').Any(segment => BuildOutput.Contains(segment, StringComparer.OrdinalIgnoreCase)));
}