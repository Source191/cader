using Source191.Cader.Application.Actions;

namespace Source191.Cader.Application;

/// <summary>The tidy-up dialog's words and what its status line reports.</summary>
public static partial class Wording
{
    private static string TidyUpWords(TidyUpOutcome outcome)
    {
        string[] counts = [.. TidyCountParts(outcome.Counts)];
        string tidied = counts.Length == 0 ? "Nothing was tidied up." : $"Tidied up {Listed(counts)}.";
        string kept = outcome.Kept.Count == 0 ? string.Empty : $" Kept {string.Join("; ", outcome.Kept.Select(line => $"{line.Name}: {KeptReason(line.Because)}"))}.";

        return tidied + kept;
    }

    private static StatusTone TidyUpTone(TidyUpOutcome outcome) => outcome.Kept.Count == 0 ? StatusTone.Success : StatusTone.Notice;

    private static string KeptReason(KeptBecause because) => because switch
    {
        KeptBecause.Refused refused => Describe(refused.Reason),
        KeptBecause.InUse => "a tab or program is using its folder",
        KeptBecause.Failed => "git or Claude Code could not remove it",
    };

    private static IEnumerable<string> TidyCountParts(TidyCounts counts)
    {
        (int Number, string One, string Many)[] parts =
        [
            (counts.Worktrees, "worktree", "worktrees"),
            (counts.Branches, "branch", "branches"),
            (counts.Folders, "folder", "folders"),
            (counts.Sessions, "session", "sessions"),
        ];

        return parts.Where(part => part.Number > 0).Select(part => part.Number == 1 ? $"1 {part.One}" : $"{part.Number} {part.Many}");
    }

    /// <summary>"a", "a and b", "a, b and c".</summary>
    private static string Listed(string[] parts) => parts.Length == 1 ? parts[0] : $"{string.Join(", ", parts[..^1])} and {parts[^1]}";
}