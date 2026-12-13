using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>The words of the console's frame: the settings row, the tab titles, the counts beside them and the key bar.</summary>
public static partial class Wording
{
    private const int BarStart = 1;
    private const int BarGap = 2;

    private static readonly string[] SecondBarRowForWorktrees = ["c", "f", "s", "p", "f5", "/", "?", "!", "q"];
    private static readonly string[] SecondBarRowForSessions = ["w", .. SecondBarRowForWorktrees];
    private static readonly string[] SecondBarRowForConfig = ["c", "f", "d", "f5", "/", "?", "!", "q"];
    private static readonly string[] FirstBarRowForWorktrees = ["d", "D", "P", "n", "o", "enter", "T"];

    public static readonly TextPart Dot = new(" · ", TextTone.Grey);

    /// <summary>The mark after the shown tab's counts while one of its loads runs: dim, and no spinner, so a refresh in the background never draws the eye.</summary>
    public static readonly TextPart Refreshing = new("↻", TextTone.Grey);

    /// <summary>The counts beside the tabs as drawn: joined by a grey dot, then a space and <see cref="Refreshing"/> while the shown tab's load runs.</summary>
    public static IReadOnlyList<TextPart> CountsLine(IReadOnlyList<TextPart> counts, bool refreshing)
    {
        IReadOnlyList<TextPart> joined = [.. counts.SelectMany((part, index) => index == 0 ? [part] : new[] { Dot, part })];
        IReadOnlyList<TextPart> mark = (refreshing, joined.Count) switch
        {
            (false, _) => [],
            (true, 0) => [Refreshing],
            (true, _) => [new TextPart(" ", TextTone.Plain), Refreshing],
        };

        return [.. joined, .. mark];
    }

    /// <summary>The console's settings row, labels orange and values white, an available update in amber: Cader and Claude; the roots are on the Config tab.</summary>
    public static IReadOnlyList<TextPart> SettingsRow(ToolVersion tool, ClaudeCodeVersion claude, UpdateStatus update, MemorySize ownMemory) =>
        [Label("Cader "), .. OwnVersion(tool, update, ownMemory), Dot, Label("Claude "), Value(ClaudeVersion(claude))];

    /// <summary>The Config counts beside the tabs: how many settings, then how much setup is left to do, in amber.</summary>
    public static IReadOnlyList<TextPart> ConfigCounts(IReadOnlyList<ConfigRow> rows)
    {
        int settings = rows.Count(row => row is not (ConfigRow.Setup or ConfigRow.Heading or ConfigRow.Account));
        int toSetUp = rows.Count(row => row is ConfigRow.Setup { State: SetupState.NotSetUp or SetupState.HiddenByTerminal });

        return [new TextPart(Count(settings, "setting"), TextTone.Plain), .. toSetUp > 0 ? [new TextPart($"{toSetUp} to set up", TextTone.Amber)] : Array.Empty<TextPart>()];
    }

    /// <summary>The Config tab's key bar: edit and the resets, then Update when a release is known; the folder and view keys below.</summary>
    public static KeyBar ConfigBar(bool updateKnown)
    {
        IReadOnlyList<string> first = ["enter", "r", "R", .. updateKnown ? ["U"] : Array.Empty<string>()];

        return new KeyBar(Placed(ConfigKeys, first, []), Placed(ConfigKeys, SecondBarRowForConfig, []));
    }

    /// <summary>A tab's title, which never changes, so the tab strip never has to measure it again.</summary>
    public static string TabTitleFor(ConsoleTab tab) => tab switch
    {
        ConsoleTab.Sessions => "Sessions",
        ConsoleTab.Worktrees => "Worktrees",
        ConsoleTab.Config => "Config",
    };

    private static TextPart Label(string text) => new(text, TextTone.Orange);

    private static TextPart Value(string text) => new(text, TextTone.Plain);

    /// <summary>The sessions counts beside the tabs: a glyph, a count and a state word per state present, in attention order, then the automated runs and their memory while any run.</summary>
    public static IReadOnlyList<TextPart> SessionCounts(IReadOnlyList<SessionRow> rows, AutomatedRuns automated)
    {
        DisplayStateKind[] order = [DisplayStateKind.NeedsInput, DisplayStateKind.Working, DisplayStateKind.Idle, DisplayStateKind.Completed, DisplayStateKind.Failed, DisplayStateKind.Stopped, DisplayStateKind.Unknown];

        return [.. order
            .Select(kind => (Kind: kind, Rows: rows.Where(row => row.Session.State.Kind == kind).ToList()))
            .Where(group => group.Rows.Count > 0)
            .Select(group => new TextPart($"{StateGlyph(group.Kind)} {group.Rows.Count} {CountedState(group.Kind, group.Rows)}", ToneOf(group.Kind))),
            .. automated.Count > 0 ? [new TextPart($"◇ {automated.Count} automated {Memory(automated.Memory)}", TextTone.Grey)] : Array.Empty<TextPart>()];
    }

    /// <summary>The worktrees counts beside the tabs: a count per health present, then how many have changes and unpushed commits.</summary>
    public static IReadOnlyList<TextPart> WorktreeCounts(IReadOnlyList<WorktreeRow> rows)
    {
        IEnumerable<TextPart> byHealth = Enum.GetValues<WorktreeHealthKind>()
            .Select(kind => (Kind: kind, Count: rows.Count(row => row.Health.Kind == kind)))
            .Where(group => group.Count > 0)
            .Select(group => new TextPart($"{group.Count} {HealthWord(group.Kind)}", ToneOf(group.Kind)));
        int dirty = rows.Count(row => row.DirtyFiles > 0);
        int unpushed = rows.Count(row => row.UnpushedCommits > 0);
        IEnumerable<TextPart> atRisk =
        [
            .. dirty > 0 ? [new TextPart($"{dirty} with changes", TextTone.Amber)] : Array.Empty<TextPart>(),
            .. unpushed > 0 ? [new TextPart($"{unpushed} with unpushed commits", TextTone.Amber)] : Array.Empty<TextPart>(),
        ];

        return [.. byHealth, .. atRisk];
    }

    /// <summary>The sessions tab's key bar: the keys that act on the selected row, then the ones the listed rows call for, New session and Update; the folder and view keys below.</summary>
    public static KeyBar SessionsBar(SessionsViewState state, bool updateKnown)
    {
        (IReadOnlyList<string> Keys, IReadOnlyList<BarWord> Words) forRow = state.Selected switch
        {
            null => ([], []),
            { Session: Session.Background { Process: JobProcess.None }, Location: SessionLocation.FolderGone } => (["d"], []),
            { Session: Session.Background { Process: JobProcess.Running } } => (["enter", "x", "d", "r", "i", "m"], []),
            { Session: Session.Background } => (["enter", "d", "r", "i"], []),
            { Session: Session.Interactive, HasTranscript: false } => (["b", "d", "i", "m"], [CloseTab]),
            _ => (["b", "i", "m"], []),
        };
        bool stoppedListed = state.List.Rows.Any(row => row.Session.State.Kind is DisplayStateKind.Stopped or DisplayStateKind.Failed);
        bool emptyTerminalListed = state.List.Rows.Any(row => row is { Session: Session.Interactive, HasTranscript: false });
        IReadOnlyList<string> first =
        [
            .. forRow.Keys,
            .. stoppedListed ? ["R"] : Array.Empty<string>(),
            .. emptyTerminalListed ? ["C"] : Array.Empty<string>(),
            "n",
            .. updateKnown ? ["U"] : Array.Empty<string>(),
        ];

        return new KeyBar(Placed(SessionsKeys, first, forRow.Words), Placed(SessionsKeys, SecondBarRowForSessions, []));
    }

    /// <summary>The worktrees tab's key bar: the keys that act on a worktree and Update when a release is known; the folder and view keys below.</summary>
    public static KeyBar WorktreesBar(bool updateKnown)
    {
        IReadOnlyList<string> first = [.. FirstBarRowForWorktrees, .. updateKnown ? ["U"] : Array.Empty<string>()];

        return new KeyBar(Placed(WorktreesKeys, first, []), Placed(WorktreesKeys, SecondBarRowForWorktrees, []));
    }

    private static string CountedState(DisplayStateKind kind, List<SessionRow> rows) => kind switch
    {
        DisplayStateKind.NeedsInput => rows.Count == 1 ? "needs input" : "need input",
        DisplayStateKind.Working => StateWord(DisplayState.Working),
        DisplayStateKind.Idle => StateWord(rows[0].Session.State),
        DisplayStateKind.Completed => StateWord(rows[0].Session.State),
        DisplayStateKind.Failed => StateWord(rows[0].Session.State),
        DisplayStateKind.Stopped => StateWord(rows[0].Session.State),
        DisplayStateKind.Unknown => StateWord(rows[0].Session.State),
    };

    private static TextTone ToneOf(DisplayStateKind kind) => kind switch
    {
        DisplayStateKind.NeedsInput => TextTone.Amber,
        DisplayStateKind.Working => TextTone.Cyan,
        DisplayStateKind.Idle => TextTone.Plain,
        DisplayStateKind.Completed => TextTone.Green,
        DisplayStateKind.Failed => TextTone.Red,
        DisplayStateKind.Stopped => TextTone.Grey,
        DisplayStateKind.Unknown => TextTone.Grey,
    };

    private static TextTone ToneOf(WorktreeHealthKind kind) => kind switch
    {
        WorktreeHealthKind.Ok => TextTone.Plain,
        WorktreeHealthKind.Locked => TextTone.Amber,
        WorktreeHealthKind.Orphan => TextTone.Red,
        WorktreeHealthKind.Broken => TextTone.Red,
        WorktreeHealthKind.Empty => TextTone.Grey,
        WorktreeHealthKind.Elsewhere => TextTone.Amber,
        WorktreeHealthKind.Branch => TextTone.Grey,
        WorktreeHealthKind.Origin => TextTone.Amber,
    };

    /// <summary>The items of one bar row, each placed two cells after the last; a word given for a key overrides its hint and tip.</summary>
    private static List<KeyBarItem> Placed(IReadOnlyList<KeyHelp> keys, IReadOnlyList<string> row, IReadOnlyList<BarWord> words)
    {
        List<KeyBarItem> items = [];
        int x = BarStart;
        // Every key a bar row names is in its view's key list, so the lookup never misses.
        Dictionary<string, KeyHelp> byKey = keys.ToDictionary(candidate => candidate.Key, StringComparer.Ordinal);
        foreach (string key in row)
        {
            KeyHelp help = byKey[key];
            KeyBarItem item = words.FirstOrDefault(word => word.Key == key) is BarWord word
                ? new(help.HelpKey, word.Word, x, word.Tip, help.Press)
                : OwnItem(help, x);
            items.Add(item);
            x = item.End + BarGap;
        }

        return items;
    }

    /// <summary>A key's item in its own words, its hint: every key a bar places has one (WordingOfKeyBarShould holds it).</summary>
    private static KeyBarItem OwnItem(KeyHelp help, int x) => new(help.HelpKey, help.Hint, x, help.Tip, help.Press);

    private const string TerminalTabTip = "Close this terminal session's tab; it was never sent a message, so nothing is lost.";

    /// <summary>On an empty terminal session's row, d closes its tab rather than deleting a session.</summary>
    private static readonly BarWord CloseTab = new("d", "Close tab", TerminalTabTip);

    /// <summary>A bar word that differs from the key's own hint, with the tip that goes with it.</summary>
    private sealed record BarWord(string Key, string Word, string Tip);

}