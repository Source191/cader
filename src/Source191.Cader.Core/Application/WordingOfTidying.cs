using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>The tidy-up dialog's words and what its status line reports.</summary>
public static partial class Wording
{
    public const string TidyUpTitle = "Tidy up";

    public static string TidyUpRemoveButton => "_Remove ticked";

    public const string TidyUpHint = "Space ticks or unticks · Enter removes what is ticked · Esc closes. A line with no box needs D on the Worktrees tab, or cannot go.";

    /// <summary>A heading in capitals, or an item with its box (none for a line that cannot be ticked), its name and what removing it would cost.</summary>
    public static string TidyUpLineText(TidyLine line, bool ticked) => line switch
    {
        TidyLine.Heading heading => TidyHeading(heading.Group),
        TidyLine.Item item => $"  {TidyBox(item, ticked)} {item.Name}{TidyWhere(item.Target)}{TidyCost(item.Verdict)}",
    };

    private static string TidyHeading(TidyGroup group) => group switch
    {
        TidyGroup.Worktrees => "WORKTREES",
        TidyGroup.Branches => "BRANCHES",
        TidyGroup.LeftoverFolders => "LEFTOVER FOLDERS",
        TidyGroup.Sessions => "SESSIONS WHOSE FOLDER HAS GONE",
    };

    private static string TidyBox(TidyLine.Item item, bool ticked) => (item.Verdict, ticked) switch
    {
        (TidyVerdict.Blocked, _) => "   ",
        (_, true) => "[x]",
        _ => "[ ]",
    };

    private static string TidyWhere(TidyTarget target) => target switch
    {
        TidyTarget.Branch branch => $" in {branch.Row.RepositoryName}",
        TidyTarget.StaleSession stale => $" in {stale.Session.WorkingDirectory.Name}",
        TidyTarget.Worktree or TidyTarget.Leftover => string.Empty,
    };

    private static string TidyCost(TidyVerdict verdict) => verdict switch
    {
        TidyVerdict.Ready => string.Empty,
        TidyVerdict.Minor minor => $" · {string.Join("; ", minor.Losses.Select(TidyLoss))}",
        TidyVerdict.Blocked blocked => $" · {TidyBlockText(blocked.Block)}",
    };

    private static string TidyLoss(MinorLoss loss) => loss switch
    {
        MinorLoss.StoppedSessions stopped => $"deletes stopped {(stopped.Names.Count == 1 ? "session" : "sessions")} {string.Join(", ", stopped.Names.Names.Select(Name))}",
        MinorLoss.IgnoredFiles ignored => $"loses {Plural(ignored.Count, "ignored file", "ignored files")}",
        MinorLoss.FinishedRecently => "finished within the last day",
    };

    private static string TidyBlockText(TidyBlock block) => block switch
    {
        TidyBlock.RunningSession running => $"kept: session {Name(running.Name)} is running there",
        TidyBlock.Locked => "kept: the worktree is locked",
        TidyBlock.LeftoverFiles leftover => $"needs D: {(leftover.AtLeast ? "at least " : string.Empty)}{leftover.Count} files git no longer tracks",
        TidyBlock.Changes changes => $"needs D: {Plural(changes.Count, "changed or untracked file", "changed or untracked files")}",
        TidyBlock.CommitsAtRisk commits => $"needs D: {Plural(commits.Count, "commit", "commits")} on no remote branch",
        TidyBlock.IgnoredFilesNotRead => "needs D: git could not list its ignored files",
    };

    private static string Plural(int count, string one, string many) => count == 1 ? $"1 {one}" : $"{count} {many}";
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