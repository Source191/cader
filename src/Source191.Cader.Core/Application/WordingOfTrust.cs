using Source191.Cader.Application.Actions;

namespace Source191.Cader.Application;

/// <summary>The words for a start Claude Code refused because the repository is not trusted yet, and for the tab that trusts it.</summary>
public static partial class Wording
{
    public static string UntrustedStartTitle => "Not trusted yet";

    public static IReadOnlyList<string> UntrustedStartButtons { get; } = ["Open a tab there", "Close"];

    /// <summary>The repository by name and full path, since a worktree made for the session is not the folder to trust, and the way back to Cader.</summary>
    public static string UntrustedStartMessage(StartSessionOutcome.NotTrusted untrusted) => string.Join('\n',
        $"Claude Code does not trust {untrusted.Repository.Name} yet, so {untrusted.Name} did not start.",
        $"Folder: {untrusted.Repository.Value}",
        string.Empty,
        $"1. Open a tab in that folder and run claude: {UntrustedStartButtons[0]} does both.",
        "2. Accept the trust prompt, then exit Claude Code.",
        $"3. Come back to Cader and press n to start {untrusted.Name} again.");

    public static string TrustTabTitle(string folderName) => $"Trust {folderName}";

    public static string TrustTabMessage(string folderName) => $"Cader: accept Claude Code's trust prompt for {folderName}, then exit Claude Code and press n in Cader.";
}