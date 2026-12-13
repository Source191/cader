using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using static Source191.Cader.Core.Tests.Application.Actions.SessionTestData;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class RenameSessionHandlerShould
{
    private readonly FakeProcessRunner processes = Processes();
    private readonly FakeTranscripts transcripts = new();
    private readonly InMemoryState store = new();
    private readonly FakeProcessRegistry registry = new();
    private readonly FakeWindowsTerminal terminal = new();

    private RenameSessionHandler Handler
    {
        get
        {
            FakeTimeProvider clock = new(Fixtures.Noon);
            OpenTabHandler openTab = new(store, registry, terminal, clock, new TabScripts(Claude, @"C:\Users\me\.dotnet\tools\cader.exe", TestSettings.Current()));

            return new(new ClaudeCli(processes, Claude), transcripts, store, new SessionTabs(store, registry), openTab);
        }
    }

    private static RenameSession Rename => new(Job(Repository, DisplayState.Idle), SessionName.From("fix-124"));

    [Fact]
    public async Task RenameBySwappingTheJobForOneResumedUnderTheNewNameKeepingTheSessionId()
    {
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(0, "backgrounded · 81cdb0f9 · fix-124", string.Empty));
        transcripts.WithMessages(SessionId.From("sess-1"));

        Outcome message = await Handler.HandleAsync(Rename, CancellationToken.None);

        List<ProcessRequest> claude = [.. processes.CapturedRequests.Where(request => request.FileName == Claude)];
        claude.Select(request => string.Join(' ', request.WithoutTitleSettings())).ShouldBe(["rm 81cdb0f9", "--bg --resume sess-1 -n fix-124"]);
        claude[1].WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository));
        message.ShouldBe(new RenameSessionOutcome.Renamed(Listed.As("fix-123"), SessionName.From("fix-124"), TabMoved: false));
    }

    [Fact]
    public async Task RefuseToRenameASessionWithNoTranscriptBecauseTheSwapWouldLoseIt()
    {
        Outcome message = await Handler.HandleAsync(Rename, CancellationToken.None);

        message.ShouldBe(new RenameSessionOutcome.NoMessages(Listed.As("fix-123")));
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task PutTheOldNameBackWhenTheResumeUnderTheNewNameFails()
    {
        processes.Answer(request => request.Arguments.Contains("fix-124"), new ProcessResult(1, string.Empty, "boom"));
        processes.Answer(request => request.Arguments.Contains("fix-123"), new ProcessResult(0, "backgrounded · 81cdb0f9 · fix-123", string.Empty));
        transcripts.WithMessages(SessionId.From("sess-1"));

        Outcome message = await Handler.HandleAsync(Rename, CancellationToken.None);

        processes.CapturedRequests.Where(request => request.FileName == Claude).Select(request => request.WithoutTitleSettings()[^1]).ShouldBe(["81cdb0f9", "fix-124", "fix-123"]);
        message.ShouldBeOfType<RenameSessionOutcome.Restored>().OldName.ShouldBe(Listed.As("fix-123"));
    }

    [Fact]
    public async Task PutAnOldNameThatIsNotASessionNameBackUnnamed()
    {
        processes.Answer(request => request.Arguments.Contains("fix-124"), new ProcessResult(1, string.Empty, "boom"));
        processes.Answer(request => request.Arguments.Contains("--resume") && !request.Arguments.Contains("-n"), new ProcessResult(0, "backgrounded · 81cdb0f9 · sess-1", string.Empty));
        transcripts.WithMessages(SessionId.From("sess-1"));
        RenameSession rename = new(Job(Repository, DisplayState.Idle) with { Name = Listed.None() }, SessionName.From("fix-124"));

        await Handler.HandleAsync(rename, CancellationToken.None);

        processes.CapturedRequests.Where(request => request.FileName == Claude).Select(request => string.Join(" ", request.WithoutTitleSettings()))
            .ShouldBe(["rm 81cdb0f9", "--bg --resume sess-1 -n fix-124", "--bg --resume sess-1"]);
    }

    [Fact]
    public async Task ReportTheRenameWhenTheReopenedTabIsRefused()
    {
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(0, "backgrounded · 81cdb0f9 · fix-124", string.Empty));
        transcripts.WithMessages(SessionId.From("sess-1"));
        await LiveTabAsync(store, registry, shell: 4000, colour: TabPalette.Default[3]);
        terminal.FailTheOpenWith = new TerminalException("Windows Terminal could not open the tab: 0x80070005");

        Outcome message = await Handler.HandleAsync(Rename, CancellationToken.None);

        message.ShouldBe(new RenameSessionOutcome.RenamedWithoutItsTab(Listed.As("fix-123"), SessionName.From("fix-124")));
        ClaudeCalls().ShouldBe("rm 81cdb0f9, --bg --resume sess-1 -n fix-124");
    }

    [Fact]
    public async Task MoveTheTab()
    {
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(0, "backgrounded · 81cdb0f9 · fix-124", string.Empty));
        transcripts.WithMessages(SessionId.From("sess-1"));
        await LiveTabAsync(store, registry, shell: 4000, colour: TabPalette.Default[3]);
        List<string> order = [];
        registry.OnEndCleanly = shell => order.Add($"shell {shell} ended after {ClaudeCalls()}");

        Outcome message = await Handler.HandleAsync(Rename, CancellationToken.None);

        order.ShouldBe(["shell 4000 ended after rm 81cdb0f9"]);
        ClaudeCalls().ShouldBe("rm 81cdb0f9, --bg --resume sess-1 -n fix-124");
        TabLaunch reopened = terminal.Opened.ShouldHaveSingleItem();
        reopened.Title.ShouldBe("fix-124");
        reopened.Colour.ShouldBe(TabPalette.Default[3]);
        message.ShouldBe(new RenameSessionOutcome.Renamed(Listed.As("fix-123"), SessionName.From("fix-124"), TabMoved: true));
    }

    [Fact]
    public async Task CloseTheTabWhenTheResumeFails()
    {
        processes.Answer(request => request.Arguments.Contains("fix-124"), new ProcessResult(1, string.Empty, "boom"));
        processes.Answer(request => request.Arguments.Contains("fix-123"), new ProcessResult(0, "backgrounded · 81cdb0f9 · fix-123", string.Empty));
        transcripts.WithMessages(SessionId.From("sess-1"));
        await LiveTabAsync(store, registry, shell: 4000);

        Outcome message = await Handler.HandleAsync(Rename, CancellationToken.None);

        registry.EndedCleanly.ShouldBe([4000]);
        terminal.Opened.ShouldBeEmpty();
        message.ShouldBe(new RenameSessionOutcome.Restored(Listed.As("fix-123"), "boom", TabClosed: true));
    }

    private string ClaudeCalls() => string.Join(", ", processes.CapturedRequests.Where(request => request.FileName == Claude).Select(request => string.Join(' ', request.WithoutTitleSettings())));

    [Fact]
    public async Task ResumeNothingWhenTheJobCannotBeRemoved()
    {
        processes.Answer(request => request.Arguments.Contains("rm"), new ProcessResult(1, string.Empty, "Session 81cdb0f9 not found"));
        transcripts.WithMessages(SessionId.From("sess-1"));
        await LiveTabAsync(store, registry, shell: 4000);

        Outcome message = await Handler.HandleAsync(Rename, CancellationToken.None);

        processes.CapturedRequests.ShouldNotContain(request => request.Arguments.Contains("--resume"));
        registry.EndedCleanly.ShouldBeEmpty();
        terminal.Opened.ShouldBeEmpty();
        message.ShouldBe(new RenameSessionOutcome.NotRemoved(Listed.As("fix-123"), "Session 81cdb0f9 not found"));
    }

    [Fact]
    public async Task ReopenTheTabWithAFreshColourWhenItsRegistrationAppearedAfterTheFirstLook()
    {
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(0, "backgrounded · 81cdb0f9 · fix-124", string.Empty));
        transcripts.WithMessages(SessionId.From("sess-1"));
        await LiveTabAsync(store, registry, shell: 4000, colour: TabPalette.Default[3]);
        OpenTabHandler openTab = new(store, registry, terminal, new FakeTimeProvider(Fixtures.Noon), new TabScripts(Claude, @"C:\Users\me\.dotnet\tools\cader.exe", TestSettings.Current()));
        RenameSessionHandler handler = new(new ClaudeCli(processes, Claude), transcripts, new EmptyOnTheFirstRead(store), new SessionTabs(store, registry), openTab);

        Outcome message = await handler.HandleAsync(Rename, CancellationToken.None);

        message.ShouldBe(new RenameSessionOutcome.Renamed(Listed.As("fix-123"), SessionName.From("fix-124"), TabMoved: true));
        terminal.Opened.ShouldHaveSingleItem().Colour.ShouldBe(TabPalette.Default[0]);
    }

    [Fact]
    public async Task LeaveTheSessionUnsupervisedWhenEvenTheOldNameCannotBeResumed()
    {
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(1, string.Empty, "boom"));
        transcripts.WithMessages(SessionId.From("sess-1"));

        Outcome message = await Handler.HandleAsync(Rename, CancellationToken.None);

        message.ShouldBe(new RenameSessionOutcome.Unsupervised(Listed.As("fix-123"), "boom", SessionId.From("sess-1"), "boom"));
    }

    /// <summary>A registry whose first read finds nothing, as when a tab registers between the look and the closing.</summary>
    private sealed class EmptyOnTheFirstRead(ITabRegistry inner) : ITabRegistry
    {
        private bool looked;

        public Task<IReadOnlyList<TabRegistration>> ReadTabsAsync()
        {
            if (looked)
            {
                return inner.ReadTabsAsync();
            }

            looked = true;

            return Task.FromResult<IReadOnlyList<TabRegistration>>([]);
        }

        public Task WriteTabAsync(TabRegistration registration) => inner.WriteTabAsync(registration);

        public Task RemoveTabAsync(Guid id) => inner.RemoveTabAsync(id);
    }
}