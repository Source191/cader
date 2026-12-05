using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Core.Tests.Architecture;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using System.Diagnostics;

namespace Source191.Cader.Core.Tests.Application.Diagnostics;

public sealed class DiagnosticLineShould
{
    private static readonly DateTimeOffset At = new(2026, 10, 29, 14, 3, 12, 345, TimeSpan.Zero);

    [Fact]
    public void StartWithTheUtcTime()
    {
        DateTimeOffset local = new(2026, 10, 29, 15, 3, 12, 345, TimeSpan.FromHours(1));

        DiagnosticLine.Render(new TimedEvent(local, new ViewShown(ViewKind.Sessions))).ShouldBe($"2026-10-29T14:03:12.345Z [{Environment.ProcessId}] view Sessions");
    }

    [Fact]
    public void NameATroubledWatchByItsKindAlone()
    {
        DiagnosticLine.Render(new TimedEvent(At, new WatchTrouble(WatchKind.Repository, WatchTroubleKind.CouldNotStart))).ShouldBe($"2026-10-29T14:03:12.345Z [{Environment.ProcessId}] watch Repository CouldNotStart");
    }

    [Fact]
    public void PutTheProcessIdAfterTheTime()
    {
        ProcessCounts counts = new();
        counts.Add(ChildCommand.For(new ProcessRequest("git", ["status"], WorkingFolder.Inherit)), 0, TimeSpan.FromMilliseconds(41));
        string process = $"[{Environment.ProcessId}]";

        DiagnosticLine.Render(new TimedEvent(At, new ViewShown(ViewKind.Sessions))).ShouldBe($"2026-10-29T14:03:12.345Z {process} view Sessions");
        DiagnosticLine.Render(counts, At).ShouldBe([$"2026-10-29T14:03:12.345Z {process} counts since start git status exit 0: 1 run, median 41 ms, p95 41 ms, longest 41 ms"]);
    }

    [Fact]
    public void SayCountsAreSinceStart()
    {
        FakeTimeProvider clock = new(Fixtures.Noon);
        RefreshCounts refreshes = new(clock, new DiagnosticLog(clock, []));
        PerformanceCounts counts = new(new ProcessCounts(), refreshes, new StallCounts(), new DurationSample(), new OwnProcessMeter(new FakeProcessRegistry().Holding(Environment.ProcessId, 1240).Using(Environment.ProcessId, Fixtures.Noon, MemorySize.FromMegabytes(96)), Environment.ProcessId));
        counts.Processes.Add(ChildCommand.For(new ProcessRequest("git", ["status"], WorkingFolder.Inherit)), 0, TimeSpan.FromMilliseconds(41));
        refreshes.Add(RefreshPart.WorktreesScan, TimeSpan.FromMilliseconds(800));

        string[] bodies = [.. DiagnosticLine.Render(counts, At).Select(line => line[$"2026-10-29T14:03:12.345Z [{Environment.ProcessId}] ".Length..])];

        bodies.ShouldBe(
        [
            "counts since start git status exit 0: 1 run, median 41 ms, p95 41 ms, longest 41 ms",
            "refreshes since start worktrees scan: 1 run, median 800 ms, p95 800 ms, longest 800 ms",
            "stalls since start ui thread: 0 stalls",
            "process now: 1,240 handles, 96 MB private memory",
        ]);
    }

    [Fact]
    public void RenderTheStart()
    {
        Started started = new(new ToolVersion("0.17.0-preview.4"), new Version(2, 1, 310), new Version(10, 0, 26100), new Version(10, 0, 1), 120, 36);

        Body(started).ShouldBe("started Cader 0.17.0-preview.4, Claude Code 2.1.310, Windows 10.0.26100, .NET 10.0.1, terminal 120x36");
    }

    [Fact]
    public void RenderAStartWithoutAClaudeCodeVersion()
    {
        Started started = new(new ToolVersion("0.17.0"), null, new Version(10, 0, 26100), new Version(10, 0, 1), 120, 36);

        Body(started).ShouldBe("started Cader 0.17.0, Claude Code unknown, Windows 10.0.26100, .NET 10.0.1, terminal 120x36");
    }

    [Fact]
    public void RenderAView()
    {
        Body(new ViewShown(ViewKind.Worktrees)).ShouldBe("view Worktrees");
    }

    [Fact]
    public void RenderPackagedNotesThatCouldNotBeRead()
    {
        Body(new PackagedNotesUnreadable(new ToolVersion("0.21.0"))).ShouldBe("no readable release notes in the package of 0.21.0");
    }

    [Fact]
    public void RenderAClearedLogInNumbersOnly()
    {
        Body(new DiagnosticLogCleared(2, 13_002_282, 0)).ShouldBe("diagnostic log cleared: 2 files, 13002282 bytes, 0 kept");
        Body(new DiagnosticLogCleared(1, 300, 1)).ShouldBe("diagnostic log cleared: 1 file, 300 bytes, 1 kept");
    }

    [Fact]
    public void RenderADialog()
    {
        Body(new DialogShown(DialogName.Settings)).ShouldBe("dialog Settings");
    }

    [Fact]
    public void RenderTheWizardOpening()
    {
        Body(new WizardOpened(3)).ShouldBe("wizard opened offering 3 repositories");
        Body(new WizardOpened(1)).ShouldBe("wizard opened offering 1 repository");
        Body(new WizardOpened(0)).ShouldBe("wizard opened offering 0 repositories");
    }

    [Fact]
    public void RenderTheWizardsFirstFilterChange()
    {
        Body(new WizardFilterStarted(TimeSpan.FromMilliseconds(12.4), CharacterKind.Whitespace, 1, ListFilled: true))
            .ShouldBe("wizard filter first changed after 12 ms: Whitespace, 1 character, list filled");
        Body(new WizardFilterStarted(TimeSpan.FromMilliseconds(1800), CharacterKind.LetterOrDigit, 2, ListFilled: false))
            .ShouldBe("wizard filter first changed after 1800 ms: LetterOrDigit, 2 characters, list not filled");
    }

    [Fact]
    public void RenderAnEffectWithItsOutcomeAndDuration()
    {
        EffectRan ran = new(CodeName.For(typeof(StopSession)), CodeName.For(typeof(StopSessionOutcome)), TimeSpan.FromMilliseconds(412.7));

        Body(ran).ShouldBe("effect StopSession -> StopSessionOutcome in 412 ms");
    }

    [Fact]
    public void RenderAFailureWithWhatFailed()
    {
        Failed failed = new(FailureSite.Load, CodeName.For(typeof(SessionsViewState)), ExceptionSummary.From(new GitException("x", inUse: false)));

        Body(failed).ShouldBe("failed Load SessionsViewState: GitException");
    }

    [Fact]
    public void RenderAFailureWithoutWhatFailed()
    {
        Failed failed = new(FailureSite.Crash, null, ExceptionSummary.From(new GitException("x", inUse: false)));

        Body(failed).ShouldBe("failed Crash: GitException");
    }

    [Fact]
    public void RecogniseACrashLineWithOrWithoutWhat()
    {
        DiagnosticLine.IsCrashLine(CrashLine(null)).ShouldBeTrue();
        DiagnosticLine.IsCrashLine(CrashLine(CodeName.For(typeof(ScreenLoop)))).ShouldBeTrue();
    }

    [Fact]
    public void RecogniseACrashLineWhoseTextStartsAtTheCrashMarkerAndOneThatEndsAtIt()
    {
        DiagnosticLine.IsCrashLine(" failed Crash: GitException").ShouldBeTrue();
        DiagnosticLine.IsCrashLine("2026-10-29T14:03:12.345Z failed Crash").ShouldBeTrue();
    }

    [Fact]
    public void NotTakeOtherLinesForACrashLine()
    {
        Failed load = new(FailureSite.Load, CodeName.For(typeof(SessionsViewState)), ExceptionSummary.From(new GitException("x", inUse: false)));

        DiagnosticLine.IsCrashLine(DiagnosticLine.Render(new TimedEvent(At, load))).ShouldBeFalse();
        DiagnosticLine.IsCrashLine(DiagnosticLine.Render(new TimedEvent(At, new ViewShown(ViewKind.Sessions)))).ShouldBeFalse();
    }

    [Fact]
    public void RenderATerminalGuiReport()
    {
        Body(new TerminalGuiReported(DiagnosticLevel.Warning, CodeName.For(typeof(ScreenLoop)), null)).ShouldBe("terminal.gui Warning from ScreenLoop");
    }

    [Fact]
    public void RenderATerminalGuiReportWithItsException()
    {
        TerminalGuiReported reported = new(DiagnosticLevel.Error, CodeName.For(typeof(ScreenLoop)), ExceptionSummary.From(new GitException("x", inUse: false)));

        Body(reported).ShouldBe("terminal.gui Error from ScreenLoop: GitException");
    }

    [Fact]
    public void RenderATerminalGuiReportWhoseRaiserIsUnknown()
    {
        Body(new TerminalGuiReported(DiagnosticLevel.Warning, null, null)).ShouldBe("terminal.gui Warning");
        Body(new TerminalGuiReported(DiagnosticLevel.Error, null, ExceptionSummary.From(new GitException("x", inUse: false)))).ShouldBe("terminal.gui Error: GitException");
    }

    [Theory]
    [InlineData(RefreshPart.SessionsListing, "slow refresh sessions listing in 3400 ms")]
    [InlineData(RefreshPart.SessionsEnrichment, "slow refresh sessions enrichment in 3400 ms")]
    [InlineData(RefreshPart.WorktreesScan, "slow refresh worktrees scan in 3400 ms")]
    [InlineData(RefreshPart.PullRequestRefresh, "slow refresh pull-request refresh in 3400 ms")]
    public void RenderASlowRefreshByPart(RefreshPart part, string line)
    {
        Body(new RefreshSlow(part, TimeSpan.FromMilliseconds(3400.9))).ShouldBe(line);
    }

    [Fact]
    public void RenderARunThatTimedOut()
    {
        ChildCommand agents = ChildCommand.For(new ProcessRequest(@"C:\Users\me\.local\bin\claude.exe", ["agents", "--json"], WorkingFolder.Inherit));

        Body(new ProcessTimedOut(agents, TimeSpan.FromSeconds(60))).ShouldBe("timed out claude agents --json after 60000 ms");
    }

    [Fact]
    public void RenderASlowRunWithItsExitCode()
    {
        ChildCommand agents = ChildCommand.For(new ProcessRequest(@"C:\Users\me\.local\bin\claude.exe", ["agents", "--json", "--all"], WorkingFolder.Inherit));

        Body(new ProcessSlow(agents, 0, TimeSpan.FromMilliseconds(6200))).ShouldBe("slow claude agents --json --all exit 0 in 6200 ms");
    }

    [Fact]
    public void RenderAStallWithNoMarkedWork()
    {
        Body(new UiThreadStalled(TimeSpan.FromMilliseconds(700), TimeSpan.FromMilliseconds(550.4))).ShouldBe("stalled ui thread for 700 ms, no marked work, gc paused 550 ms");
    }

    [Fact]
    public void RenderAStallWithTheLongestMarkedWork()
    {
        Body(new UiThreadStalledRunning(TimeSpan.FromMilliseconds(820), CodeName.For(typeof(WorktreeRowsLoaded)), TimeSpan.FromMilliseconds(610.6), TimeSpan.Zero))
            .ShouldBe("stalled ui thread for 820 ms, longest marked work WorktreeRowsLoaded 610 ms, gc paused 0 ms");
    }
    [Fact]
    public void RenderACountWithItsWriteTimeAndTypicalFigures()
    {
        ProcessCounts counts = new();
        ChildCommand agents = ChildCommand.For(new ProcessRequest(@"C:\Users\me\.local\bin\claude.exe", ["agents", "--json"], WorkingFolder.Inherit));
        foreach (int milliseconds in Enumerable.Repeat(1650, 95).Concat(Enumerable.Repeat(2100, 24)))
        {
            counts.Add(agents, 0, TimeSpan.FromMilliseconds(milliseconds));
        }

        counts.Add(agents, 0, TimeSpan.FromMilliseconds(4900));

        DiagnosticLine.Render(counts, At).ShouldBe([$"2026-10-29T14:03:12.345Z [{Environment.ProcessId}] counts since start claude agents --json exit 0: 120 runs, median 1650 ms, p95 2100 ms, longest 4900 ms"]);
    }

    [Fact]
    public void SayWhichFigureWindowsRefusedInTheProcessNowLine()
    {
        FakeProcessRegistry registry = new FakeProcessRegistry().Using(Environment.ProcessId, Fixtures.Noon, MemorySize.FromMegabytes(1500));
        PerformanceCounts counts = new(new ProcessCounts(), new RefreshCounts(new FakeTimeProvider(Fixtures.Noon), new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), [])), new StallCounts(), new DurationSample(), new OwnProcessMeter(registry, Environment.ProcessId));

        DiagnosticLine.Render(counts, At).ShouldContain($"2026-10-29T14:03:12.345Z [{Environment.ProcessId}] process now: unknown handles, 1.5 GB private memory");
    }

    [Fact]
    public void RenderTheStallCountsEvenWithNone()
    {
        StallCounts stalls = new();
        PerformanceCounts counts = new(new ProcessCounts(), new RefreshCounts(new FakeTimeProvider(Fixtures.Noon), new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), [])), stalls, new DurationSample(), new OwnProcessMeter(new FakeProcessRegistry(), Environment.ProcessId));
        string[] none = [.. DiagnosticLine.Render(counts, At)];

        foreach (int milliseconds in (int[])[150, 180, 820])
        {
            stalls.Add(TimeSpan.FromMilliseconds(milliseconds));
        }

        none.ShouldBe([$"2026-10-29T14:03:12.345Z [{Environment.ProcessId}] stalls since start ui thread: 0 stalls", $"2026-10-29T14:03:12.345Z [{Environment.ProcessId}] process now: unknown handles, unknown private memory"]);
        DiagnosticLine.Render(counts, At).ShouldBe([$"2026-10-29T14:03:12.345Z [{Environment.ProcessId}] stalls since start ui thread: 3 stalls, median 180 ms, p95 820 ms, longest 820 ms", $"2026-10-29T14:03:12.345Z [{Environment.ProcessId}] process now: unknown handles, unknown private memory"]);
    }

    public static TheoryData<Type> EventTypes => DiagnosticEventsShould.EventTypes;

    [Theory]
    [MemberData(nameof(EventTypes))]
    public void RenderEveryEvent(Type type)
    {
        System.Reflection.ConstructorInfo constructor = type.GetConstructors().Single(candidate => candidate.GetParameters().All(parameter => parameter.ParameterType != type));
        object?[] arguments = [.. constructor.GetParameters().Select(parameter => Placeholder(parameter.ParameterType))];
        DiagnosticEvent diagnostic = (DiagnosticEvent)constructor.Invoke(arguments);

        Body(diagnostic).ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void RefuseAnEventItDoesNotKnow()
    {
        Should.Throw<UnreachableException>(() => DiagnosticLine.Render(new TimedEvent(At, new Unknown())));
    }

    private static object? Placeholder(Type type)
    {
        Type underlying = Nullable.GetUnderlyingType(type) ?? type;
        if (type != underlying)
        {
            return null;
        }

        return underlying switch
        {
            _ when underlying.IsEnum => Enum.GetValues(underlying).GetValue(0),
            _ when underlying == typeof(int) => 2,
            _ when underlying == typeof(long) => 2L,
            _ when underlying == typeof(bool) => true,
            _ when underlying == typeof(TimeSpan) => TimeSpan.FromMilliseconds(412),
            _ when underlying == typeof(Version) => new Version(2, 1, 310),
            _ when underlying == typeof(ToolVersion) => new ToolVersion("0.20.0"),
            _ when underlying == typeof(CodeName) => CodeName.For(typeof(StopSession)),
            _ when underlying == typeof(ExceptionSummary) => ExceptionSummary.From(new GitException("x", inUse: false)),
            _ when underlying == typeof(ChildCommand) => ChildCommand.For(new ProcessRequest("git", ["status"], WorkingFolder.Inherit)),
            _ => throw new NotSupportedException($"{type.Name} needs a placeholder."),
        };
    }

    private sealed record Unknown : DiagnosticEvent;

    private static string CrashLine(CodeName? what) => DiagnosticLine.Render(new TimedEvent(At, new Failed(FailureSite.Crash, what, ExceptionSummary.From(new InvalidOperationException()))));

    private static string Body(DiagnosticEvent diagnostic)
    {
        return DiagnosticLine.Render(new TimedEvent(At, diagnostic))[$"2026-10-29T14:03:12.345Z [{Environment.ProcessId}] ".Length..];
    }
}