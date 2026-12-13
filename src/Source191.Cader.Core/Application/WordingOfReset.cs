using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using System.Diagnostics;
using System.Globalization;

namespace Source191.Cader.Application;

/// <summary>The words for putting settings back to their defaults, and for what a changed refresh interval costs.</summary>
public static partial class Wording
{
    public static string RefreshChangeTitle => "Change how often this refreshes";

    public static IReadOnlyList<string> RefreshChangeButtons { get; } = ["Save", "Keep editing"];

    public static IReadOnlyList<string> ResetButtons { get; } = ["Reset", "Keep"];

    public static string ResetTitle(ResetTarget target) => target is ResetTarget.Everything ? "Reset every setting" : $"Reset {SettingName(target)}";

    /// <summary>What saving the changed intervals means, each in lines short enough for a dialog.</summary>
    public static string RefreshChangeQuestion(IReadOnlyList<RefreshChange> changes) => string.Join("\n\n", changes.Select(Cost));

    /// <summary>Each setting that changes, as it is and as it would be, then what a changed interval costs.</summary>
    public static string ResetQuestion(ResetDecision.Ask ask)
    {
        IEnumerable<string> changes = ask.Changed.Select(changed => $"  {SettingName(changed)}: {SettingValue(changed, ask.Before)} -> {SettingValue(changed, ask.After)}");
        IReadOnlyList<RefreshChange> refreshes = RefreshChange.Between(ask.Before, ask.After);
        IEnumerable<string> costs = refreshes.Count == 0 ? [] : [string.Empty, RefreshChangeQuestion(refreshes)];
        IEnumerable<string> kept = ask.Target is ResetTarget.Everything ? [string.Empty, "The accounts, recent repositories and created worktrees stay as they are."] : [];

        return string.Join('\n', ["Put back to the default, and save?", .. changes, .. costs, .. kept]);
    }

    /// <summary>A setting's name, as its Config row has it.</summary>
    public static string SettingName(ResetTarget target) => target switch
    {
        ResetTarget.RepositoryRoots => "Repository roots",
        ResetTarget.WorktreeRoot => "Worktree root",
        ResetTarget.OpenFolderWith => "Open folder with",
        ResetTarget.DefaultBase => "Default base",
        ResetTarget.BeforeBranching => "Before branching",
        ResetTarget.DefaultPlace => "Default place",
        ResetTarget.PowerShellProfile => "PowerShell profile",
        ResetTarget.SessionsRefresh => "Sessions refresh",
        ResetTarget.WorktreesRefresh => "Worktrees refresh",
        ResetTarget.CheckForUpdates => "Check for updates",
        ResetTarget.DiagnosticLog => "Diagnostic log",
        ResetTarget.Everything => "Every setting",
    };

    /// <summary>Asked only for a changed setting, one at a time, never for every setting at once.</summary>
    private static string SettingValue(ResetTarget target, Settings settings) => target switch
    {
        ResetTarget.RepositoryRoots => string.Join(", ", settings.RepositoryRoots),
        ResetTarget.WorktreeRoot => settings.WorktreeRoot.Value,
        ResetTarget.OpenFolderWith => settings.Editor.Preset == EditorPreset.Custom ? settings.Editor.Executable : Describe(settings.Editor.Preset),
        ResetTarget.DefaultBase => Describe(settings.DefaultBase),
        ResetTarget.BeforeBranching => Describe(settings.BeforeBranching),
        ResetTarget.DefaultPlace => Describe(settings.DefaultPlace),
        ResetTarget.PowerShellProfile => settings.RunPowerShellProfile ? "on" : "off",
        ResetTarget.SessionsRefresh => Describe(settings.SessionsRefresh),
        ResetTarget.WorktreesRefresh => Describe(settings.WorktreesRefresh),
        ResetTarget.CheckForUpdates => settings.CheckForUpdates ? "on" : "off",
        ResetTarget.DiagnosticLog => settings.DiagnosticLog ? "on" : "off",
        ResetTarget.Everything => throw new UnreachableException(),
    };

    private static string Cost(RefreshChange change) => string.Join('\n', Costs(change));

    private static string[] Costs(RefreshChange change) => change switch
    {
        RefreshChange.Faster => [Interval(change), $"{About(change)} instead of {Runs(change.From)}", Each(change.Tab), MostShow],
        RefreshChange.TurnedOn => [Interval(change), About(change), Each(change.Tab), MostShow],
        RefreshChange.Slower => [Interval(change), $"{About(change)} instead of {Runs(change.From)}.", $"A change the folder watches miss shows up to {change.To.Seconds.ToString(CultureInfo.InvariantCulture)} seconds late.", MostShow],
        RefreshChange.TurnedOff => [Interval(change), .. WithoutATimer(change.Tab)],
    };

    private const string MostShow = "Most changes show within about two seconds whatever the interval.";

    private static string Interval(RefreshChange change) => $"{TabName(change.Tab)} refresh: {Describe(change.To)}, where it is {Describe(change.From)}.";

    private static string About(RefreshChange change) => $"That is about {Runs(change.To)} {(change.Tab is RefreshedTab.Sessions ? "runs of Claude Code" : "rescans")} an hour";

    private static string Runs(RefreshInterval interval) => (3600 / interval.Seconds).ToString(CultureInfo.InvariantCulture);

    private static string Each(RefreshedTab tab) => tab switch
    {
        RefreshedTab.Sessions => "(each about 2 seconds, and 190 MB while it runs).",
        RefreshedTab.Worktrees => "while the tab is shown (each reads git's status in every worktree).",
    };

    private static string TabName(RefreshedTab tab) => tab switch
    {
        RefreshedTab.Sessions => "Sessions",
        RefreshedTab.Worktrees => "Worktrees",
    };

    private static string[] WithoutATimer(RefreshedTab tab) => tab switch
    {
        RefreshedTab.Sessions =>
        [
            "There is no timer: a change Claude Code records, showing the tab, an action and F5",
            "still list the sessions. A change the folder watches miss waits for one of them.",
        ],
        RefreshedTab.Worktrees =>
        [
            "There is no timer: a change the folder watches hear, showing the tab, an action and F5",
            "still rescan. Changed files and unpushed commits wait for one of them.",
        ],
    };
}