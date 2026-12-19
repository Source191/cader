using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using static Source191.Cader.Core.Tests.Application.Actions.SessionTestData;

namespace Source191.Cader.Core.Tests.Application.Effects;

public sealed class EffectDispatcherShould
{
    private const string DiagnosticLogFile = @"C:\Users\me\AppData\Local\Cader\cader.log";

    private readonly FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly DiagnosticLog log;

    public EffectDispatcherShould()
    {
        log = new DiagnosticLog(clock, []);
    }

    [Fact]
    public async Task RouteAnEffectToItsHandler()
    {
        EffectDispatcher dispatcher = new EffectDispatcher(log, clock).Register(new StopSessionHandler(new ClaudeCli(processes, Claude), new SessionTabs(new InMemoryState(), new FakeProcessRegistry())));
        StopSession stop = new(Job(Repository));

        dispatcher.Handles(typeof(StopSession)).ShouldBeTrue();
        (await dispatcher.DispatchAsync(stop, CancellationToken.None)).ShouldBe(new StopSessionOutcome.Stopped(Listed.As("fix-123"), TabClosed: false));
        processes.CapturedRequests.Single().Arguments.ShouldBe(["stop", "81cdb0f9"]);
    }

    [Fact]
    public async Task RecordEachEffectThatRuns()
    {
        EffectDispatcher dispatcher = new EffectDispatcher(log, clock).Register(new StopSessionHandler(new ClaudeCli(processes, Claude), new SessionTabs(new InMemoryState(), new FakeProcessRegistry())));

        await dispatcher.DispatchAsync(new StopSession(Job(Repository)), CancellationToken.None);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new EffectRan(CodeName.For(typeof(StopSession)), CodeName.For(typeof(StopSessionOutcome.Stopped)), TimeSpan.Zero)]);
        DiagnosticLine.Render(log.Snapshot().Single()).ShouldNotContain("81cdb0f9");
    }

    [Fact]
    public async Task RecordHowLongTheHandlerTook()
    {
        processes.OnRun = _ => clock.Advance(TimeSpan.FromMilliseconds(412));
        EffectDispatcher dispatcher = new EffectDispatcher(log, clock).Register(new StopSessionHandler(new ClaudeCli(processes, Claude), new SessionTabs(new InMemoryState(), new FakeProcessRegistry())));

        await dispatcher.DispatchAsync(new StopSession(Job(Repository)), CancellationToken.None);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new EffectRan(CodeName.For(typeof(StopSession)), CodeName.For(typeof(StopSessionOutcome.Stopped)), TimeSpan.FromMilliseconds(412))]);
    }

    [Fact]
    public async Task RecordNothingWhenAHandlerFailsAndLetTheFailureThrough()
    {
        EffectDispatcher dispatcher = new EffectDispatcher(log, clock).Register(new FailingStop());

        await Should.ThrowAsync<GitException>(() => dispatcher.DispatchAsync(new StopSession(Job(Repository)), CancellationToken.None));

        log.Snapshot().ShouldBeEmpty();
    }

    [Fact]
    public async Task RefuseAnUnregisteredEffectByName()
    {
        EffectDispatcher dispatcher = new(log, clock);
        Quit quit = new();

        dispatcher.Handles(typeof(Quit)).ShouldBeFalse();
        InvalidOperationException refusal = await Should.ThrowAsync<InvalidOperationException>(() => dispatcher.DispatchAsync(quit, CancellationToken.None));
        refusal.Message.ShouldBe("No handler is registered for Quit.");
    }

    [Fact]
    public void HaveAHandlerForEveryEffectTheReducersCanProduce()
    {
        InMemoryState store = new();
        GitCli git = new(processes, "git", new FakeTimeProvider(Fixtures.Noon));
        ClaudeCli claude = new(processes, Claude);
        LaunchService launches = new(claude, git, new BaseUpdater(git, new BaseFetches(git, clock)), store, store, store, new WorktreeIncludeCopier(git), clock, new LaunchProgress(), new Source191.Cader.Application.Diagnostics.DiagnosticLog(clock, []));
        EffectPorts ports = new(claude, git, new FakeProcessRegistry(), new FakeTranscripts(), new FakeWindowsTerminal(), store, store, store, clock, new FakeClipboard(), new FakeDesktop(), new FakeEditorLocator(), new FakeFolders(), new FakeCrashFile(), new FakeDiagnosticLogFiles(), store);
        using AccountCatalogue accounts = new(claude, store, clock);
        EffectDispatcher dispatcher = Composition.Handlers(ports, launches, new LaunchProgress(), new LaunchHold(), new TabScripts(Claude, @"C:\Users\me\.dotnet\tools\cader.exe", TestSettings.Current()), TestSettings.Current(), accounts, new OwnProcess(4242, FolderPath.From(@"C:\Users\me"), InstallKind.Winget, UpdateChannel.Stable, FolderPath.From(@"C:\Users\me\AppData\Local\Microsoft\WinGet\Packages\Source191.Cader_winget"), new ProgramLocation.Missing(), new ProgramLocation.Missing()), log, DiagnosticLogFile, new WorktreeRemover(git, store, new FakeFolders(), TestSettings.Current(), clock));
        // A dialog effect that is dispatched itself once its dialog has been answered.
        Type[] dispatchedAfterTheirDialog = [typeof(CloseEmptyTerminals), typeof(ClearDiagnosticLog)];

        IEnumerable<Type> background = typeof(ViewEffect).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.IsAssignableTo(typeof(ViewEffect)))
            .Where(type => !type.IsAssignableTo(typeof(ILeavesScreen)) && !type.IsAssignableTo(typeof(ISwitchesTab)) && !type.IsAssignableTo(typeof(IRefreshesTab)) && !type.IsAssignableTo(typeof(IConsultsSessions)) && !type.IsAssignableTo(typeof(IDialogEffect)));

        background.Concat(dispatchedAfterTheirDialog)
            .Where(type => !dispatcher.Handles(type))
            .ShouldBeEmpty("every background effect needs a registration in Composition.Handlers");
    }

    private sealed class FailingStop : IEffectHandler<StopSession>
    {
        public Task<Outcome> HandleAsync(StopSession effect, CancellationToken cancellationToken)
        {
            throw new GitException(@"fatal: C:\Users\me\source\repos\Northwind.Orders", inUse: false);
        }
    }
}