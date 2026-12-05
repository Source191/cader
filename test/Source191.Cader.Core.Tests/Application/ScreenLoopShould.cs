using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using System.Diagnostics;

namespace Source191.Cader.Core.Tests.Application;

public sealed class ScreenLoopShould : IDisposable
{
    private static readonly ToolVersion Running = new("0.9.0");
    private const string Changelog = "## 0.9.0\n### Added\n- A key that opens the Northwind order (#171)\n";

    private readonly FakeProcessRegistry registry = new FakeProcessRegistry().Running(100, Fixtures.Noon);
    private readonly FakeTerminalConsole console = new();
    private readonly DiagnosticLog log = new(new FakeTimeProvider(Fixtures.Noon), []);
    private readonly StringWriter terminal = new();
    private readonly Announcements announcements = new();

    [Fact]
    public async Task AnnounceAnUpdateMadeOutsideCaderWithoutHoldingTheScreen()
    {
        InMemoryState state = new();
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.8.0"));
        ScriptedConsoleScreen screen = new(state => new ConsoleExit(state, new Quit()));
        PackagedNotes packaged = Packaged(Changelog);
        ScreenLoop loop = Loop(screen, whatsNew: new WhatsNewOnStart(Running, state, packaged), packaged: packaged);

        await loop.RunAsync(processId: 100, CancellationToken.None);
        await loop.StartTask;

        screen.Given.Single().ShouldBe(ConsoleState.Empty);
        announcements.Take().ShouldBe(new StatusMessage.UpdatedTo(ReleaseVersions.Version("0.9.0")));
    }

    [Fact]
    public async Task RunTheScreenBeforeTheStartIsDecided()
    {
        BlockedLastRun lastRun = new();
        PackagedNotes packaged = Packaged(Changelog);
        ScreenLoop loop = Loop(new ScriptedConsoleScreen(state => new ConsoleExit(state, new Quit())), whatsNew: new WhatsNewOnStart(Running, lastRun, packaged), packaged: packaged);

        int exitCode = await loop.RunAsync(processId: 100, CancellationToken.None);

        exitCode.ShouldBe(0);
        loop.StartTask.IsCompleted.ShouldBeFalse();
        lastRun.Release();
        await loop.StartTask;
    }

    [Fact]
    public async Task ReadTheInstalledNotesAsTheConsoleOpens()
    {
        PackagedNotes packaged = Packaged(Changelog);
        ScreenLoop loop = Loop(new ScriptedConsoleScreen(state => new ConsoleExit(state, new Quit())), packaged: packaged);

        await loop.RunAsync(processId: 100, CancellationToken.None);
        await loop.StartTask;

        packaged.Shown.ShouldBeOfType<RunningNotes.Read>().Notes.Sections.Single().Version.ShouldBe(ReleaseVersions.Version("0.9.0"));
    }

    [Fact]
    public async Task AnnounceNothingOnAFirstEverStart()
    {
        ScreenLoop loop = Loop(new ScriptedConsoleScreen(state => new ConsoleExit(state, new Quit())));

        await loop.RunAsync(processId: 100, CancellationToken.None);
        await loop.StartTask;

        announcements.Take().ShouldBe(StatusMessage.None);
    }

    [Fact]
    public async Task LogAFailedStartDecisionAndOpenTheConsole()
    {
        PackagedNotes packaged = Packaged(Changelog);
        ScreenLoop loop = Loop(new ScriptedConsoleScreen(state => new ConsoleExit(state, new Quit())), whatsNew: new WhatsNewOnStart(Running, new UnreadableLastRun(), packaged), packaged: packaged);

        int exitCode = await loop.RunAsync(processId: 100, CancellationToken.None);
        await loop.StartTask;

        exitCode.ShouldBe(0);
        announcements.Take().ShouldBe(StatusMessage.None);
        Failed failed = log.Snapshot().Select(timed => timed.Event).OfType<Failed>().Single();
        failed.Site.ShouldBe(FailureSite.WhatsNew);
        failed.What.ShouldBe(CodeName.For(typeof(WhatsNewOnStart)));
    }

    [Fact]
    public async Task StartTheUpdateCheckWhenTheConsoleOpens()
    {
        InMemoryState records = new();
        await records.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-1), new NewestRelease.Found(ReleaseVersions.Version("0.10.0"))));
        FakePackageVersions packages = new(["0.10.0"]);
        UpdateCheck updates = new(Running, UpdateChannel.Stable, () => true, records, packages, new PackagedNotes(Running, new FakePackagedReleaseNotes(), new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), [])), new Announcements(), new FakeTimeProvider(Fixtures.Noon));
        ScreenLoop loop = Loop(new ScriptedConsoleScreen(state => new ConsoleExit(state, new Quit())), updates);

        await loop.RunAsync(processId: 100, CancellationToken.None);
        await loop.UpdateCheckTask;

        updates.Status.ShouldBe(new UpdateStatus.Available(ReleaseVersions.Version("0.9.0"), ReleaseVersions.Version("0.10.0")));
        packages.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task LogAFailedUpdateCheckAndKeepRunning()
    {
        UpdateCheck updates = new(Running, UpdateChannel.Stable, () => true, new UnwritableRecords(Fixtures.Noon.AddDays(-1)), new FakePackageVersions(["0.9.0"]), new PackagedNotes(Running, new FakePackagedReleaseNotes(), new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), [])), new Announcements(), new FakeTimeProvider(Fixtures.Noon));
        ScreenLoop loop = Loop(new ScriptedConsoleScreen(state => new ConsoleExit(state, new Quit())), updates);

        int exitCode = await loop.RunAsync(processId: 100, CancellationToken.None);
        await loop.UpdateCheckTask;

        exitCode.ShouldBe(0);
        updates.Status.ShouldBe(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.9.0")));
        Failed failed = log.Snapshot().Select(timed => timed.Event).OfType<Failed>().Single();
        failed.Site.ShouldBe(FailureSite.UpdateCheck);
        failed.What.ShouldBe(CodeName.For(typeof(UpdateCheck)));
    }

    [Fact]
    public async Task LogNothingWhenTheUpdateCheckIsCancelled()
    {
        UpdateCheck updates = new(Running, UpdateChannel.Stable, () => true, new UnwritableRecords(Fixtures.Noon.AddDays(-1)), new FakePackageVersions(["0.9.0"]), new PackagedNotes(Running, new FakePackagedReleaseNotes(), new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), [])), new Announcements(), new FakeTimeProvider(Fixtures.Noon));
        ScreenLoop loop = Loop(new ScriptedConsoleScreen(state => new ConsoleExit(state, new Quit())), updates);

        await loop.RunAsync(processId: 100, new CancellationToken(canceled: true));

        await Should.ThrowAsync<OperationCanceledException>(() => loop.UpdateCheckTask);
        log.Snapshot().Select(timed => timed.Event).OfType<Failed>().ShouldBeEmpty();
    }

    [Fact]
    public async Task LabelTheOwnTabAtStartAndClearItOnQuit()
    {
        ScriptedConsoleScreen screen = new(state => new ConsoleExit(state, new Quit()));

        int exitCode = await Loop(screen).RunAsync(processId: 100, CancellationToken.None);

        exitCode.ShouldBe(0);
        console.Coloured.ShouldBe([TabPalette.Green]);
        console.TitledOnly.ShouldBe(0);
        console.Cleared.ShouldBe(1);
    }

    [Fact]
    public async Task TitleTheOwnTabAloneWhenItCannotBeRegistered()
    {
        ScriptedConsoleScreen screen = new(state => new ConsoleExit(state, new Quit()));

        await Loop(screen).RunAsync(processId: 200, CancellationToken.None);

        console.Coloured.ShouldBeEmpty("process 200 has no start time to register under");
        console.TitledOnly.ShouldBe(1);
    }

    [Fact]
    public async Task StartOnTheSessionsTabAndQuitWhenTheConsoleLeavesWithQuit()
    {
        ScriptedConsoleScreen screen = new(state => new ConsoleExit(state, new Quit()));

        await Loop(screen).RunAsync(processId: 100, CancellationToken.None);

        screen.Given.Single().ShouldBe(ConsoleState.Empty);
        console.Cleared.ShouldBe(1);
    }

    [Fact]
    public async Task RunTheScreenOnceAndRefuseAnyOtherWayOut()
    {
        ScriptedConsoleScreen screen = new(state => new ConsoleExit(state, new AttachToSession(JobId.From("81cdb0f9"))));

        UnreachableException refused = await Should.ThrowAsync<UnreachableException>(() => Loop(screen).RunAsync(processId: 100, CancellationToken.None));
        refused.Message.ShouldBe("Only quit leaves the console, but AttachToSession did.");

        screen.Given.Count.ShouldBe(1, "only quit leaves the console, so it is never run a second time");
        console.Recovered.ShouldBe(0);
        (console.Coloured.Count + console.TitledOnly).ShouldBe(1, "the tab is labelled once, at start");
    }

    private ScreenLoop Loop(ScriptedConsoleScreen screen, UpdateCheck? updates = null, WhatsNewOnStart? whatsNew = null, PackagedNotes? packaged = null)
    {
        OwnTab ownTab = new(new InMemoryState(), registry, new FakeTimeProvider(Fixtures.Noon));
        UpdateCheck checkTurnedOff = new(Running, UpdateChannel.Stable, () => false, new InMemoryState(), new FakePackageVersions([]), Packaged(Changelog), new Announcements(), new FakeTimeProvider(Fixtures.Noon));
        PackagedNotes notes = packaged ?? Packaged(Changelog);
        WhatsNewOnStart firstEverStart = new(Running, new InMemoryState(), notes);

        return new ScreenLoop(screen, ownTab, console, new UpdateWatch(updates ?? checkTurnedOff, new FakeTimeProvider(Fixtures.Noon), log), whatsNew ?? firstEverStart, notes, announcements, log);
    }

    private PackagedNotes Packaged(string changelog) => new(Running, new FakePackagedReleaseNotes(changelog), log);

    public void Dispose()
    {
        terminal.Dispose();
    }

    /// <summary>A last-run record whose read waits until the test releases it, to show the screen never waits for it.</summary>
    private sealed class BlockedLastRun : ILastRunVersion
    {
        private readonly TaskCompletionSource released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Release()
        {
            released.SetResult();
        }

        public async Task<LastRun> ReadLastRunAsync()
        {
            await released.Task;

            return new LastRun.Ran(ReleaseVersions.Version("0.8.0"));
        }

        public Task WriteLastRunAsync(ReleaseVersion version)
        {
            return Task.CompletedTask;
        }
    }

    /// <summary>A last-run record that cannot be read, as when the state folder is locked.</summary>
    private sealed class UnreadableLastRun : ILastRunVersion
    {
        public Task<LastRun> ReadLastRunAsync()
        {
            throw new IOException(@"C:\Users\me\AppData\Local\Cader\last-run.json is in use.");
        }

        public Task WriteLastRunAsync(ReleaseVersion version)
        {
            return Task.CompletedTask;
        }
    }
    /// <summary>An update-check record that reads but cannot be written, as when the state folder is read-only.</summary>
    private sealed class UnwritableRecords(DateTimeOffset checkedAt) : IUpdateCheckRecords
    {
        public Task<UpdateCheckRecord> ReadUpdateCheckAsync()
        {
            return Task.FromResult<UpdateCheckRecord>(new UpdateCheckRecord.Checked(checkedAt, new NewestRelease.Found(ReleaseVersions.Version("0.9.0"))));
        }

        public Task WriteUpdateCheckAsync(UpdateCheckRecord.Checked record)
        {
            throw new UnauthorizedAccessException(@"Access to C:\Users\me\AppData\Local\Cader\update-check.json is denied.");
        }
    }
}