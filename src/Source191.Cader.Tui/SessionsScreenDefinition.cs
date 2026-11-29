using Source191.Cader.Application;
using Source191.Cader.Application.Detail;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using System.Collections.Concurrent;
using System.Diagnostics;
using Terminal.Gui.Drawing;

namespace Source191.Cader.Tui;

/// <summary>The sessions view as the shared table screen shows it: its layout, columns, colours and the effects its keys raise.</summary>
internal sealed class SessionsScreenDefinition(StateTransitionNotifier notifier, SessionActivity activity, string claudeExecutable, FolderLabels folders, IDetailSource<SessionRow> detail, RefreshSchedule schedule)
    : IScreenDefinition<SessionsViewState, SessionRow>
{
    public ConsoleTab Tab => ConsoleTab.Sessions;

    public TabRefresh Refresh => new TabRefresh.Every(schedule);

    public TableDetail<SessionRow> Detail => new TableDetail<SessionRow>.Pane(detail);

    public string WaitingText(SessionsViewState state) => Wording.WaitingText(ConsoleTab.Sessions);

    public string LoadFailurePrefix => Wording.LoadFailurePrefix(ConsoleTab.Sessions);

    public string HelpText => Wording.SessionsHelp(claudeExecutable);

    public IReadOnlyList<TableColumn<SessionRow>> Columns { get; } =
    [
        TableColumn<SessionRow>.Plain(Wording.NameColumn, (row, _, width) => TextFit.CutEnd(Wording.Name(row.Session.Name), width), new ColumnFit.Elastic()),
        new(Wording.TabColumn, (row, _, _) => Swatch(row), new ColumnFit.Natural(), TabPaint),
        TableColumn<SessionRow>.Plain(Wording.StateColumn, (row, _, _) => $"{Wording.StateGlyph(row.Session.State.Kind)} {Wording.StateWord(row.Session.State)}", new ColumnFit.Natural()),
        TableColumn<SessionRow>.Plain(Wording.PullRequestColumn, (row, _, _) => Wording.PullRequestCell(row.PullRequest), new ColumnFit.Natural()),
        TableColumn<SessionRow>.Plain(Wording.AccountColumn, (row, _, _) => Wording.AccountCell(row.Account), new ColumnFit.Natural()),
        TableColumn<SessionRow>.Plain(Wording.AgeColumn, (row, now, _) => Durations.Age(now - row.Session.StartedAt), new ColumnFit.RightAligned()),
    ];

    private static readonly CellPaint HollowBlock = new CellPaint.Text(Palette.Grey);
    private static readonly CellPaint Unpainted = new CellPaint.None();

    // The cell is painted on every draw, so each tab colour's fill is worked out once; the colours are the tab palette's.
    private static readonly ConcurrentDictionary<TabColour, CellPaint> Fills = new();

    /// <summary>The block keeps its tab's colour, in the shade the tab shows while the console's own tab is selected, on every row, the selected one too; a plain claude in its own terminal shows a grey hollow block.</summary>
    private static CellPaint TabPaint(SessionRow row)
    {
        return row switch
        {
            { Session: Session.Interactive } => HollowBlock,
            { Tab: LiveTab.Open { Colour: TabColour colour } } => Fills.GetOrAdd(colour, FillOf),
            _ => Unpainted,
        };
    }

    private static CellPaint FillOf(TabColour colour) => Color.TryParse(TabShade.Unselected(colour), out Color? parsed) ? new CellPaint.Fill(parsed.Value) : Unpainted;
    public Color RowColour(SessionRow row) => Palette.ForState(row.Session.State.Kind);

    public string RowTip(SessionRow row) => Wording.SessionRowTip(row);

    /// <summary>The repository's name; outside a repository the folder's label, after the folder gone mark once the folder has gone. The place and branch are the pane's.</summary>
    public string Heading(SessionRow first) => first.Location switch
    {
        SessionLocation.Outside => folders.For(first.Session.WorkingDirectory),
        SessionLocation.InRepository inRepository => inRepository.Name,
        SessionLocation.FolderGone => Wording.FolderGone(folders.For(first.Session.WorkingDirectory)),
        _ => throw new UnreachableException(),
    };

    public IReadOnlyList<TextPart> Counts(SessionsViewState state) => Wording.SessionCounts(state.List.Rows, state.AutomatedRuns);

    public KeyBar Bar(SessionsViewState state, bool updateKnown) => Wording.SessionsBar(state, updateKnown);

    public SessionsViewState WithMessage(SessionsViewState state, StatusMessage message) => state with { Message = message };

    public ViewUpdate<SessionsViewState> Reduce(SessionsViewState state, ViewInput input) => SessionsView.Reduce(state, input);

    public void OnInput(SessionsViewState before, ViewInput input)
    {
        if (input is RowsLoaded loaded)
        {
            notifier.Observe(before.List.Rows, loaded.Rows);
            activity.Observe(before.List.Rows, loaded.Rows);
        }
    }

    /// <summary>A filled cell while a session tab shows the session, a hollow block for a session started outside the console in its own tab, nothing otherwise.</summary>
    private static string Swatch(SessionRow row)
    {
        return row switch
        {
            { Session: Session.Interactive } => Wording.TerminalSwatch,
            { Tab: LiveTab.Open } => Wording.TabBlock,
            _ => string.Empty,
        };
    }
}