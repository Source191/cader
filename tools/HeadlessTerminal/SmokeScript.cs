using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.HeadlessTerminal;

/// <summary>
/// The smoke run's steps, built from Wording so a renamed title or a rebound key needs no change here: open and cancel
/// the Keys help, the new-session wizard (checking its Before branching choice shows whole) and the problem report on the sessions view, the repository roots dialog and its folder picker, the Open folder with dialog and its file picker (Custom chosen) the Before branching dialog and the Sessions refresh dialog on the Config tab, then on the worktrees view its help, the tidy-up dialog,
/// the force-remove confirmation, the fixed-folder wizard and the solution chooser for the named worktree, and quit. Dialogs are recognised by the tab title each one sets,
/// views by a column only that view has; a key is looked up by its hint, and a lost hint fails with its name.
/// </summary>
public static class SmokeScript
{
    private static readonly TimeSpan Slow = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan Usual = TimeSpan.FromSeconds(20);

    /// <summary>F3, which opens the folder picker from the repository roots dialog (its button reads <see cref="Wording.BrowseButton"/>).</summary>
    private const string Browse = "\u001bOR";

    /// <summary>The last choice of Before branching, which shows only when the whole selector fits its dialog.</summary>
    private static readonly string LastBeforeBranching = Wording.Describe(Enum.GetValues<BeforeBranching>()[^1]);

    /// <summary>The Down arrow, which moves between the Open folder with dialog's choices.</summary>
    private const string Down = "\u001b[B";

    /// <param name="worktreeFolder">The folder name of an idle linked worktree under a repository root, holding two solutions: force remove is refused with no dialog while a session uses it, and s asks only when there is more than one.</param>
    public static IReadOnlyList<SmokeStep> Build(string worktreeFolder)
    {
        IReadOnlyList<KeyHelp> sessions = Wording.SessionsKeys;
        IReadOnlyList<KeyHelp> worktrees = Wording.WorktreesKeys;
        IReadOnlyList<KeyHelp> config = Wording.ConfigKeys;
        CaptureMarker sessionsView = new CaptureMarker.ScreenText(ColumnOnlyIn(Wording.SessionsColumns, Wording.WorktreesColumns));
        CaptureMarker worktreesView = new CaptureMarker.ScreenText(ColumnOnlyIn(Wording.WorktreesColumns, Wording.SessionsColumns));
        CaptureMarker configView = new CaptureMarker.ScreenText(ColumnOnlyIn(Wording.ConfigColumns, [.. Wording.SessionsColumns, .. Wording.WorktreesColumns]));
        CaptureMarker closed = new CaptureMarker.Title(Wording.TabTitle);
        string escape = Sequence("esc");

        return
        [
            new SmokeStep(sessionsView, KeyFor(sessions, "Help"), Slow),
            new SmokeStep(Opened(DialogName.Keys), escape, Usual),
            new SmokeStep(closed, KeyFor(sessions, "New session"), Usual),
            // The wizard's Before branching choice sits low in the form, so its caption and last choice show only while the dialog is tall enough.
            new SmokeStep(Opened(DialogName.NewSession), string.Empty, Usual),
            new SmokeStep(new CaptureMarker.ScreenText(Wording.WizardBeforeBranchingCaption), string.Empty, Usual),
            new SmokeStep(new CaptureMarker.ScreenText(LastBeforeBranching), escape, Usual),
            new SmokeStep(closed, KeyFor(sessions, "Report"), Usual),
            new SmokeStep(Opened(DialogName.ProblemReport), escape, Usual),
            new SmokeStep(closed, TabKeys(sessions, ConsoleTab.Sessions, ConsoleTab.Config), Usual),
            // The Config tab opens on the first repository root, and Enter edits the roots in a setting's dialog, where F3 opens the folder picker.
            new SmokeStep(configView, KeyFor(config, "Edit"), Usual),
            new SmokeStep(Opened(DialogName.Settings), Browse, Usual),
            new SmokeStep(Opened(DialogName.FolderPicker), escape, Usual),
            new SmokeStep(Opened(DialogName.Settings), escape, Usual),
            // The filter finds the Open folder with row whatever the roots are, by the last word of its name alone, since no step yet proves a typed space reaches the filter;
            // in its dialog Custom is the last choice, and F3 opens the file picker only while it is chosen.
            new SmokeStep(closed, KeyFor(config, "Filter") + Wording.ConfigSetting(new ConfigRow.OpenFolderWith(EditorChoice.VsCode)).Split(' ')[^1], Usual),
            new SmokeStep(CaptureMarker.Nothing, Sequence("enter"), Usual),
            new SmokeStep(CaptureMarker.Nothing, KeyFor(config, "Edit"), Usual),
            new SmokeStep(Opened(DialogName.Settings), string.Concat(Enumerable.Repeat(Down, Enum.GetValues<EditorPreset>().Length - 1)) + " " + Browse, Usual),
            new SmokeStep(Opened(DialogName.FilePicker), escape, Usual),
            new SmokeStep(Opened(DialogName.Settings), escape, Usual),
            // Before branching is found the same way, by the last word of its name; its dialog has three choices, the last of which must show.
            new SmokeStep(closed, KeyFor(config, "Filter") + Wording.ConfigSetting(new ConfigRow.BeforeBranching(BeforeBranching.Fetch)).Split(' ')[^1], Usual),
            new SmokeStep(CaptureMarker.Nothing, Sequence("enter"), Usual),
            new SmokeStep(CaptureMarker.Nothing, KeyFor(config, "Edit"), Usual),
            new SmokeStep(Opened(DialogName.Settings), string.Empty, Usual),
            new SmokeStep(new CaptureMarker.ScreenText(Wording.BeforeBranchingCaption), string.Empty, Usual),
            new SmokeStep(new CaptureMarker.ScreenText(LastBeforeBranching), escape, Usual),
            // Sessions refresh is found by the first word of its name, as its last word names the Worktrees refresh row too; its dialog's caption shows over its one box.
            new SmokeStep(closed, KeyFor(config, "Filter") + Wording.ConfigSetting(new ConfigRow.SessionsRefresh(RefreshInterval.Off)).Split(' ')[0], Usual),
            new SmokeStep(CaptureMarker.Nothing, Sequence("enter"), Usual),
            new SmokeStep(CaptureMarker.Nothing, KeyFor(config, "Edit"), Usual),
            new SmokeStep(Opened(DialogName.Settings), string.Empty, Usual),
            new SmokeStep(new CaptureMarker.ScreenText(Wording.RefreshCaption), escape, Usual),
            new SmokeStep(closed, TabKeys(config, ConsoleTab.Config, ConsoleTab.Worktrees), Usual),
            new SmokeStep(worktreesView, string.Empty, Usual),
            // The scan has finished once the table's title names a selection; keys typed into the filter before then are lost.
            // The WORKTREE cell reads "repository › slug", so the folder name itself is not on screen until the title or the filter shows it.
            new SmokeStep(new CaptureMarker.ScreenText(SelectionMarker(worktreeFolder)), KeyFor(worktrees, "Help"), Slow),
            new SmokeStep(Opened(DialogName.Keys), escape, Usual),
            // CI seeds an empty leftover folder in the worktree root, so the tidy-up always has a line to show.
            new SmokeStep(closed, KeyFor(worktrees, "Tidy up"), Usual),
            new SmokeStep(Opened(DialogName.TidyUp), escape, Usual),
            new SmokeStep(closed, KeyFor(worktrees, "Filter") + worktreeFolder, Usual),
            new SmokeStep(CaptureMarker.Nothing, Sequence("enter"), Usual),
            new SmokeStep(CaptureMarker.Nothing, KeyFor(worktrees, "Force remove"), Usual),
            new SmokeStep(Opened(DialogName.ForceRemove), escape, Usual),
            new SmokeStep(closed, KeyFor(worktrees, "New session"), Usual),
            // The fixed-folder wizard shares the new-session tab title, so its own dialog title tells it apart.
            new SmokeStep(new CaptureMarker.ScreenText($"New session in {worktreeFolder}"), escape, Usual),
            // The worktree holds two solutions, neither named after its repository, so s asks which one.
            new SmokeStep(closed, KeyFor(worktrees, "Open solution"), Usual),
            new SmokeStep(Opened(DialogName.OpenSolution), escape, Usual),
            // Esc would only clear the filter typed above, so Left goes back.
            new SmokeStep(closed, TabKeys(worktrees, ConsoleTab.Worktrees, ConsoleTab.Sessions), Usual),
            new SmokeStep(sessionsView, KeyFor(sessions, "Quit"), Usual),
        ];
    }

    /// <summary>
    /// The What's new dialog before an update, on a stable build that has recorded a newer release (a development build
    /// never offers one, so CI's smoke cannot reach it): U opens it at once with Update now focused, Esc closes it, and the
    /// console quits.
    /// </summary>
    public static IReadOnlyList<SmokeStep> WhatsNewBeforeUpdate()
    {
        IReadOnlyList<KeyHelp> sessions = Wording.SessionsKeys;
        CaptureMarker sessionsView = new CaptureMarker.ScreenText(ColumnOnlyIn(Wording.SessionsColumns, Wording.WorktreesColumns));

        return
        [
            new SmokeStep(sessionsView, KeyFor(sessions, "Update"), Slow),
            new SmokeStep(Opened(DialogName.WhatsNew), Sequence("esc"), Usual),
            new SmokeStep(new CaptureMarker.Title(Wording.TabTitle), KeyFor(sessions, "Quit"), Usual),
        ];
    }

    /// <summary>
    /// The first start of a stable build newer than the one <c>last-run.json</c> names: the console opens at once and the
    /// status line says it was updated, U opens What's new for the running version, Esc closes it, and the console quits.
    /// </summary>
    public static IReadOnlyList<SmokeStep> WhatsNewOnStart()
    {
        IReadOnlyList<KeyHelp> sessions = Wording.SessionsKeys;

        return
        [
            new SmokeStep(new CaptureMarker.ScreenText(AfterVersion(Wording.Describe(new StatusMessage.UpdatedTo(Version)))), KeyFor(sessions, "Update"), Slow),
            new SmokeStep(Opened(DialogName.WhatsNew), Sequence("esc"), Usual),
            new SmokeStep(new CaptureMarker.Title(Wording.TabTitle), KeyFor(sessions, "Quit"), Usual),
        ];
    }
    /// <summary>What a terminal sends for the first key with this hint; the help's names esc and enter, and its arrows, become their sequences.</summary>
    public static string KeyFor(IReadOnlyList<KeyHelp> keys, string hint)
    {
        KeyHelp help = keys.FirstOrDefault(key => key.Hint == hint)
            ?? throw new InvalidOperationException($"No key has the hint \"{hint}\"; the smoke script looks keys up by their hints in Wording.");

        return Sequence(help.Key);
    }

    /// <summary>The keys that step from one tab to another, which have no bar hint: the help's arrow to the right or left, once for each tab between them.</summary>
    public static string TabKeys(IReadOnlyList<KeyHelp> keys, ConsoleTab from, ConsoleTab to)
    {
        int steps = (int)to - (int)from;
        string line = steps > 0 ? "the tab to the right" : "the tab to the left";
        string arrow = Sequence(keys.First(key => key.Line == line).Key);

        return string.Concat(Enumerable.Repeat(arrow, Math.Abs(steps)));
    }

    /// <summary>What a terminal sends for a key as the help names it.</summary>
    private static string Sequence(string key) => key switch
    {
        "esc" => "\u001b",
        "enter" => "\r",
        "→" => "\u001b[C",
        "←" => "\u001b[D",
        _ => key,
    };

    private static CaptureMarker.Title Opened(DialogName dialog) => new(Wording.TabTitleDuring(dialog));

    /// <summary>A version that stands for the running one, whose words are left out of a marker.</summary>
    private static readonly ReleaseVersion Version = ReleaseVersion.From("9.9.9");

    /// <summary>A message's words after <see cref="Version"/>, so the marker matches whatever version runs.</summary>
    private static string AfterVersion(string message) => message[(message.IndexOf(Version.ToString(), StringComparison.Ordinal) + Version.ToString().Length)..];

    /// <summary>The words a table title puts before the selected row's name (", selected: "), taken from Wording so a reworded title moves the marker with it.</summary>
    private static string SelectionMarker(string selected)
    {
        string title = Wording.Describe(new TableTitle("worktree", 1, 1, string.Empty, selected));

        return title[title.IndexOf(',', StringComparison.Ordinal)..^selected.Length];
    }

    private static string ColumnOnlyIn(IReadOnlyList<ColumnHelp> view, IReadOnlyList<ColumnHelp> other)
        => view.First(column => other.All(otherColumn => otherColumn.Name != column.Name)).Name;
}