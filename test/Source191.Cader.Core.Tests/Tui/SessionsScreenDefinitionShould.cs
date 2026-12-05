using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Detail;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using Source191.Cader.Tui;
using Terminal.Gui.Drawing;

namespace Source191.Cader.Core.Tests.Tui;

public sealed class SessionsScreenDefinitionShould
{
    private static readonly FolderPath Folder = FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Billing-invoice-pdf");

    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly System.Text.StringBuilder terminal = new();
    private readonly SessionsScreenDefinition definition;
    private readonly RefreshSchedule schedule;

    public SessionsScreenDefinitionShould()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
        SessionActivity activity = new(clock);
        DetailLoader loader = new(new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), new InMemoryState(), activity, new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), []));
        FolderLabels folders = new(TestSettings.Current(TestSettings.For([@"C:\Users\me\source\repos"], @"D:\work")), FolderPath.From(@"C:\Users\me"));
        schedule = new RefreshSchedule(() => RefreshTimes.Sessions, clock, new LaunchHold());
        definition = new SessionsScreenDefinition(new StateTransitionNotifier(new StringWriter(terminal)), activity, @"C:\Users\me\.local\bin\claude.exe", folders, new SessionDetails(loader, clock), schedule);
    }

    [Fact]
    public void ListItsColumnsAsWordingDoes()
    {
        definition.Columns.Select(column => column.Help).ShouldBe(Wording.SessionsColumns);
    }

    [Fact]
    public void HaveNoRepositoryColumn()
    {
        definition.Columns.Select(column => column.Help.Name).ShouldNotContain("REPOSITORY");
    }

    [Fact]
    public void MakeNameTheElasticColumn()
    {
        TableColumn<SessionRow> name = definition.Columns.Single(column => column.Fit is ColumnFit.Elastic);
        SessionRow row = Row(new Session.Background(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("northwind-orders-cosmos-change-feed-monitoring-spike"), Folder, Fixtures.Noon, DisplayState.Idle, new JobProcess.None()), new LiveTab.None());

        name.Help.ShouldBeSameAs(Wording.NameColumn);
        name.Cell(row, Fixtures.Noon, 20).ShouldBe("northwind-orders-co…");
        name.Cell(row, Fixtures.Noon, 60).ShouldBe("northwind-orders-cosmos-change-feed-monitoring-spike");
    }

    [Fact]
    public void RightAlignAge()
    {
        TableColumn<SessionRow> age = definition.Columns.Single(column => column.Help == Wording.AgeColumn);

        age.Fit.ShouldBe(new ColumnFit.RightAligned());
        age.Cell(Row(new Session.Background(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("fix-123"), Folder, Fixtures.Noon.AddMinutes(-5), DisplayState.Idle, new JobProcess.None()), new LiveTab.None()), Fixtures.Noon, int.MaxValue).ShouldBe("5m");
    }

    [Fact]
    public void PaintOnlyTheTabCell()
    {
        SessionRow open = Row(new Session.Background(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("fix-123"), Folder, Fixtures.Noon, DisplayState.Idle, new JobProcess.None()), new LiveTab.Open(new TabColour("Yellow", "#FFB900")));
        SessionRow plain = Row(new Session.Interactive(SessionId.From("81cdb0f9-0000-4000-8000-000000000002"), Listed.As("plain"), Folder, Fixtures.Noon, DisplayState.Idle, ProcessId: 4242), new LiveTab.None());

        definition.Columns.Where(column => column.Help != Wording.TabColumn).Select(column => column.Paint(open)).ShouldAllBe(paint => paint is CellPaint.None);
        definition.Columns.Single(column => column.Help == Wording.TabColumn).Paint(open).ShouldBe(new CellPaint.Fill(new Color(0x6D, 0x57, 0x20)), "Windows Terminal's measured unselected yellow tab");
        definition.Columns.Single(column => column.Help == Wording.TabColumn).Paint(plain).ShouldBe(new CellPaint.Text(Palette.Grey));
    }

    [Fact]
    public void PaintTheTabCellWithOnePaintPerColourOnceSeen()
    {
        TableColumn<SessionRow> tab = definition.Columns.Single(column => column.Help == Wording.TabColumn);
        SessionRow open = Row(new Session.Background(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("fix-123"), Folder, Fixtures.Noon, DisplayState.Idle, new JobProcess.None()), new LiveTab.Open(new TabColour("Yellow", "#FFB900")));
        SessionRow plain = Row(new Session.Interactive(SessionId.From("81cdb0f9-0000-4000-8000-000000000002"), Listed.As("plain"), Folder, Fixtures.Noon, DisplayState.Idle, ProcessId: 4242), new LiveTab.None());
        SessionRow none = Row(new Session.Background(SessionId.From("81cdb0f9-0000-4000-8000-000000000003"), JobId.From("81cdb0f9"), Listed.As("fix-456"), Folder, Fixtures.Noon, DisplayState.Idle, new JobProcess.None()), new LiveTab.None());
        SessionRow[] rows = [open, plain, none];

        rows.ShouldAllBe(row => ReferenceEquals(tab.Paint(row), tab.Paint(row)));
        Allocations.Of(() =>
        {
            foreach (SessionRow row in rows)
            {
                tab.Paint(row);
            }
        }).ShouldBe(0);
    }

    [Fact]
    public void ShowEveryColumnOfARow()
    {
        SessionRow row = Row(new Session.Background(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("fix-123"), Folder, Fixtures.Noon.AddHours(-3), DisplayState.Idle, new JobProcess.None()), new LiveTab.Open(new TabColour("Yellow", "#FFB900")));

        definition.Columns.Select(column => column.Cell(row, Fixtures.Noon, int.MaxValue)).ShouldBe(
        [
            "fix-123",
            Wording.TabBlock,
            $"{Wording.StateGlyph(DisplayStateKind.Idle)} {Wording.StateWord(DisplayState.Idle)}",
            string.Empty,
            string.Empty,
            "3h00m",
        ]);
    }

    [Fact]
    public void NameAHeadingByRepositoryFolderOrFolderGone()
    {
        Session.Background session = new(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("fix-123"), Folder, Fixtures.Noon, DisplayState.Stopped, new JobProcess.None());
        SessionRow inRepository = Row(session, new LiveTab.None()) with { Location = new SessionLocation.InRepository("Northwind.Billing", FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing")) };
        SessionRow outside = Row(session with { WorkingDirectory = FolderPath.From(@"C:\Users\me\scratch\notes") }, new LiveTab.None()) with { Location = new SessionLocation.Outside("notes") };
        SessionRow gone = Row(session, new LiveTab.None()) with { Location = new SessionLocation.FolderGone("Northwind.Billing-invoice-pdf") };
        IScreenDefinition<SessionsViewState, SessionRow> screen = definition;

        screen.Heading(inRepository).ShouldBe("Northwind.Billing");
        screen.Heading(outside).ShouldBe(@"~\scratch\notes");
        screen.Heading(gone).ShouldBe(@"folder gone: ~\source\worktrees\Northwind.Billing-invoice-pdf");
    }

    [Fact]
    public void AnswerARowTipOnlyForASessionWhoseFolderHasGone()
    {
        SessionRow present = Row(new Session.Background(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("fix-123"), Folder, Fixtures.Noon, DisplayState.Stopped, new JobProcess.None()), new LiveTab.None());
        SessionRow gone = present with { Location = new SessionLocation.FolderGone("Northwind.Billing-invoice-pdf") };
        IScreenDefinition<SessionsViewState, SessionRow> screen = definition;

        screen.RowTip(gone).ShouldBe(Wording.SessionRowTip(gone));
        screen.RowTip(gone).ShouldNotBeEmpty();
        screen.RowTip(present).ShouldBeEmpty();
    }

    [Fact]
    public void ShowAPlainClaudeWithItsHollowBlock()
    {
        SessionRow row = Row(new Session.Interactive(SessionId.From("81cdb0f9-0000-4000-8000-000000000002"), Listed.As("plain"), Folder, Fixtures.Noon, DisplayState.Working, ProcessId: 4242), new LiveTab.None());

        definition.Columns.Single(column => column.Help == Wording.TabColumn).Cell(row, Fixtures.Noon, int.MaxValue).ShouldBe(Wording.TerminalSwatch);
    }

    public static TheoryData<DisplayStateKind, Color> StatesAndTheirColours => new()
    {
        { DisplayStateKind.Working, Palette.Cyan },
        { DisplayStateKind.NeedsInput, Palette.Amber },
        { DisplayStateKind.Idle, Palette.White },
        { DisplayStateKind.Completed, Palette.Green },
        { DisplayStateKind.Failed, Palette.Red },
        { DisplayStateKind.Stopped, Palette.Grey },
        { DisplayStateKind.Unknown, Palette.Grey },
    };

    [Theory]
    [MemberData(nameof(StatesAndTheirColours))]
    public void ColourARowByItsState(DisplayStateKind kind, Color colour)
    {
        DisplayState state = KnownState(kind);
        SessionRow row = Row(new Session.Background(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("fix-123"), Folder, Fixtures.Noon, state, new JobProcess.None()), new LiveTab.None());

        definition.RowColour(row).ShouldBe(colour);
    }

    [Fact]
    public void TellTheNotifierWhenALoadedRowStartsWaiting()
    {
        Session.Background idle = new(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("fix-123"), Folder, Fixtures.Noon, DisplayState.Idle, new JobProcess.None());
        Session.Background waiting = idle with { State = DisplayState.NeedsInput };
        SessionsViewState before = SessionsViewState.Empty with { List = SessionsViewState.Empty.List.Load([Row(idle, new LiveTab.None())]) };

        definition.OnInput(before, new RowsLoaded([Row(waiting, new LiveTab.None())]));

        terminal.ToString().ShouldBe("\a");
    }

    private static DisplayState KnownState(DisplayStateKind kind) => kind switch
    {
        DisplayStateKind.Working => DisplayState.Working,
        DisplayStateKind.NeedsInput => DisplayState.NeedsInput,
        DisplayStateKind.Idle => DisplayState.Idle,
        DisplayStateKind.Completed => DisplayState.Completed,
        DisplayStateKind.Failed => DisplayState.Failed,
        DisplayStateKind.Stopped => DisplayState.Stopped,
        DisplayStateKind.Unknown => new DisplayState.Unknown("odd words"),
    };

    [Fact]
    public void NameItsTab()
    {
        definition.Tab.ShouldBe(ConsoleTab.Sessions);
    }

    private static SessionRow Row(Session session, LiveTab tab) => new(session, new SessionLocation.Outside("Northwind.Billing"), new Head.OnBranch(BranchName.From("invoice-pdf")), tab, HasTranscript: true);
}
