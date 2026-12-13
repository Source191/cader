using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class WordingOfKeyBarShould
{
    private const int MostCells = 118;

    private static readonly SessionRow Running = Background("sess-1", "fix-123", DisplayState.Working, process: new JobProcess.Running(100));
    private static readonly SessionRow Stopped = Background("sess-2", "old-spike", DisplayState.Stopped, process: new JobProcess.None());
    private static readonly SessionRow EmptyTerminal = Terminal("sess-3", "repos-93", hasTranscript: false);
    private static readonly SessionRow BusyTerminal = Terminal("sess-4", "repos-94", hasTranscript: true);

    private static readonly string[] SecondSessionsRow = ["w Waiting", "c Copy path", "f Open folder", "s Open solution", "p Open PR", "F5 Refresh", "/ Filter", "? Help", "! Report", "q Quit"];

    [Fact]
    public void NameTheKeysForARunningBackgroundSession()
    {
        KeyBar bar = Wording.SessionsBar(Selecting([Running], Running), updateKnown: false);

        Texts(bar.First).ShouldBe(["Enter Open", "x Stop", "d Delete", "r Rename", "i Describe", "m Memory", "n New session"]);
        Texts(bar.Second).ShouldBe(SecondSessionsRow);
    }

    [Fact]
    public void NameTheKeysForATerminalSessionNeverSentAMessage()
    {
        KeyBar bar = Wording.SessionsBar(Selecting([Running, EmptyTerminal], EmptyTerminal), updateKnown: false);

        Texts(bar.First).ShouldBe(["b Adopt", "d Close tab", "i Describe", "m Memory", "C Close empty", "n New session"]);
        bar.First[1].Tip.ShouldBe("Close this terminal session's tab; it was never sent a message, so nothing is lost.");
        bar.First[0].Tip.ShouldBe(Wording.SessionsKeys.Single(key => key.Key == "b").Tip, "a key without a bar word keeps its own tip");
    }

    [Fact]
    public void LeaveDeleteOutForATerminalSessionWithMessages()
    {
        KeyBar bar = Wording.SessionsBar(Selecting([BusyTerminal], BusyTerminal), updateKnown: false);

        Texts(bar.First).ShouldBe(["b Adopt", "i Describe", "m Memory", "n New session"]);
    }

    [Fact]
    public void OfferResumeWhileAStoppedSessionIsListedAndLeaveStopAndMemoryOffAStoppedRow()
    {
        KeyBar onRunning = Wording.SessionsBar(Selecting([Running, Stopped], Running), updateKnown: false);
        KeyBar onStopped = Wording.SessionsBar(Selecting([Running, Stopped], Stopped), updateKnown: false);

        Texts(onRunning.First).ShouldBe(["Enter Open", "x Stop", "d Delete", "r Rename", "i Describe", "m Memory", "R Resume", "n New session"]);
        Texts(onStopped.First).ShouldBe(["Enter Open", "d Delete", "r Rename", "i Describe", "R Resume", "n New session"]);
    }

    [Fact]
    public void OfferOnlyDeleteForAStoppedSessionWhoseFolderHasGone()
    {
        SessionLocation gone = new SessionLocation.FolderGone("Northwind.Orders-fix-123");
        SessionRow stoppedGone = Stopped with { Location = gone };
        SessionRow runningGone = Running with { Location = gone };

        KeyBar onStopped = Wording.SessionsBar(Selecting([stoppedGone], stoppedGone), updateKnown: false);
        KeyBar onRunning = Wording.SessionsBar(Selecting([runningGone], runningGone), updateKnown: false);

        Texts(onStopped.First).ShouldBe(["d Delete", "R Resume", "n New session"]);
        Texts(onRunning.First).ShouldBe(["Enter Open", "x Stop", "d Delete", "r Rename", "i Describe", "m Memory", "n New session"]);
    }

    [Fact]
    public void EndTheFirstRowWithUpdateOnlyWhenAReleaseIsKnown()
    {
        Wording.SessionsBar(Selecting([Running], Running), updateKnown: true).First[^1].ShouldBe(Wording.SessionsBar(Selecting([Running], Running), updateKnown: true).First.Single(item => item.Key == "U"));
        Texts(Wording.SessionsBar(Selecting([Running], Running), updateKnown: true).First)[^1].ShouldBe("U Update");
        Wording.WorktreesBar(updateKnown: true).First[^1].Key.ShouldBe("U");
        Wording.SessionsBar(Selecting([Running], Running), updateKnown: false).First.ShouldNotContain(item => item.Key == "U");
    }

    [Fact]
    public void OfferOnlyWhatNeedsNoRowWhenNothingIsSelected()
    {
        KeyBar bar = Wording.SessionsBar(SessionsViewState.Empty, updateKnown: false);

        Texts(bar.First).ShouldBe(["n New session"]);
        Texts(bar.Second).ShouldBe(SecondSessionsRow);
    }

    [Fact]
    public void NameTheWorktreesKeys()
    {
        KeyBar bar = Wording.WorktreesBar(updateKnown: false);

        Texts(bar.First).ShouldBe(["d Remove", "D Force remove", "P Prune", "n New session", "o Open shell", "Enter Open session", "T Tidy up"]);
        Texts(bar.Second).ShouldBe(["c Copy path", "f Open folder", "s Open solution", "p Open PR", "F5 Refresh", "/ Filter", "? Help", "! Report", "q Quit"]);
    }

    [Fact]
    public void NameTheConfigKeys()
    {
        KeyBar bar = Wording.ConfigBar(updateKnown: false);

        Texts(bar.First).ShouldBe(["Enter Edit", "r Reset", "R Reset all"]);
        Texts(bar.Second).ShouldBe(["c Copy", "f Open folder", "d Clear log", "F5 Refresh", "/ Filter", "? Help", "! Report", "q Quit"]);
    }

    [Fact]
    public void AddUpdateToTheConfigBarWhenAReleaseIsKnown()
    {
        KeyBar bar = Wording.ConfigBar(updateKnown: true);

        Texts(bar.First).ShouldBe(["Enter Edit", "r Reset", "R Reset all", "U Update"]);
    }

    [Fact]
    public void PlaceEachItemOneCellFromTheEdgeAndTwoCellsAfterTheLast()
    {
        KeyBar bar = Wording.SessionsBar(Selecting([Running], Running), updateKnown: false);

        bar.First[0].X.ShouldBe(1);
        bar.First[1].X.ShouldBe(1 + "Enter Open".Length + 2);
        bar.First.ShouldAllBe(item => item.Tip.Length > 0);
    }

    [Fact]
    public void GiveEveryItemOnEveryBarAWord()
    {
        SessionRow[] everyKind = [Running, Stopped, EmptyTerminal, BusyTerminal];
        List<KeyBar> bars = [Wording.WorktreesBar(updateKnown: true), Wording.ConfigBar(updateKnown: true)];
        bars.AddRange(everyKind.Select(selected => Wording.SessionsBar(Selecting(everyKind, selected), updateKnown: true)));

        bars.SelectMany(bar => bar.First.Concat(bar.Second)).ShouldAllBe(item => item.Word.Length > 0, "a key without a hint would be placed by its help line instead");
    }

    [Fact]
    public void DropRefreshBeforeHelpAndQuitOnANarrowTerminal()
    {
        KeyBar bar = Wording.SessionsBar(Selecting([Running], Running), updateKnown: false).FittedTo(80);

        Texts(bar.Second).ShouldBe(["w Waiting", "c Copy path", "f Open folder", "s Open solution", "? Help", "q Quit"]);
    }

    [Fact]
    public void FitTheKeyBarAt120ForEveryRowKind()
    {
        SessionRow[] everyKind = [Running, Stopped, EmptyTerminal, BusyTerminal];
        bool[] both = [false, true];
        foreach (bool updateKnown in both)
        {
            foreach (SessionRow selected in everyKind)
            {
                KeyBar bar = Wording.SessionsBar(Selecting(everyKind, selected), updateKnown);
                bar.Width.ShouldBeLessThanOrEqualTo(MostCells, $"{selected.Session.Name} with update {updateKnown}");
            }

            Wording.WorktreesBar(updateKnown).Width.ShouldBeLessThanOrEqualTo(MostCells);
            Wording.ConfigBar(updateKnown).Width.ShouldBeLessThanOrEqualTo(MostCells);
        }
    }

    private static string[] Texts(IReadOnlyList<KeyBarItem> items) => [.. items.Select(item => $"{item.Key} {item.Word}")];

    private static SessionsViewState Selecting(SessionRow[] rows, SessionRow selected)
    {
        SessionsViewState loaded = SessionsView.Reduce(SessionsViewState.Empty, new RowsLoaded(rows)).State;

        return loaded with { List = loaded.List.Select(selected.Session.SessionId.Value) };
    }

    private static SessionRow Background(string id, string name, DisplayState state, JobProcess process)
    {
        Session.Background session = new(SessionId.From(id), JobId.From("81cdb0f9"), Listed.As(name), FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders"), DateTimeOffset.UnixEpoch, state, process);

        return new SessionRow(session, new SessionLocation.InRepository("Northwind.Orders", session.WorkingDirectory), new Head.OnBranch(BranchName.From("main")), new LiveTab.None(), HasTranscript: true);
    }

    private static SessionRow Terminal(string id, string name, bool hasTranscript)
    {
        Session.Interactive session = new(SessionId.From(id), Listed.As(name), FolderPath.From(@"C:\Users\me\source\repos"), DateTimeOffset.UnixEpoch, DisplayState.Idle, ProcessId: 200);

        return new SessionRow(session, new SessionLocation.Outside("repos"), new Head.Unknown(), new LiveTab.None(), hasTranscript);
    }

    [Fact]
    public void PassEachItemsKeyThrough()
    {
        KeyBar bar = Wording.SessionsBar(Selecting([Running], Running), updateKnown: false);

        bar.First.Concat(bar.Second).ShouldAllBe(item => Wording.SessionsKeys.Any(help => help.Press == item.Press && help.HelpKey == item.Key));
    }
}