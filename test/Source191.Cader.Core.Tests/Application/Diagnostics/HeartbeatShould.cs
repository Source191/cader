using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Diagnostics;

public sealed class HeartbeatShould
{
    private static readonly CodeName Rows = CodeName.For(typeof(WorktreeRowsLoaded));
    private static readonly CodeName Key = CodeName.For(typeof(KeyPressed));
    private static readonly CodeName Drawing = CodeName.For(typeof(Heartbeat));

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 11, 1, 10, 0, 0, TimeSpan.Zero));
    private readonly StallCounts stalls = new();
    private readonly DiagnosticLog log;
    private readonly Heartbeat heartbeat;

    public HeartbeatShould()
    {
        log = new DiagnosticLog(clock, []);
        heartbeat = new Heartbeat(clock, stalls, log);
    }

    [Fact]
    public void BeatFourTimesASecond()
    {
        Heartbeat.Interval.ShouldBe(TimeSpan.FromMilliseconds(250));
    }

    [Fact]
    public void SetTheBaselineOnTheFirstBeat()
    {
        clock.Advance(TimeSpan.FromSeconds(10));

        heartbeat.Beat();

        stalls.Figures().ShouldBe(DurationFigures.None);
        log.Snapshot().ShouldBeEmpty();
    }

    [Fact]
    public void CountABeatMoreThanAHundredMillisecondsLate()
    {
        heartbeat.Beat();
        BeatAfter(250);
        BeatAfter(430);
        BeatAfter(300);
        BeatAfter(350);

        TimeSpan stall = TimeSpan.FromMilliseconds(180);
        stalls.Figures().ShouldBe(new DurationFigures(1, stall, stall, stall), "a beat 50 ms late, or exactly 100 ms late, is not a stall");
        log.Snapshot().ShouldBeEmpty();
    }

    [Fact]
    public void RecordABeatMoreThanHalfASecondLate()
    {
        heartbeat.Beat();
        BeatAfter(1070);
        BeatAfter(750);

        stalls.Figures().ShouldBe(new DurationFigures(2, TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(820), TimeSpan.FromMilliseconds(820)));
        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalled(TimeSpan.FromMilliseconds(820))], "a beat exactly 500 ms late is counted but not recorded");
    }

    [Fact]
    public void IgnoreAGapLongerThanThirtySeconds()
    {
        heartbeat.Beat();
        clock.Advance(TimeSpan.FromMinutes(40));
        heartbeat.Beat();
        BeatAfter(250);

        stalls.Figures().ShouldBe(DurationFigures.None);
        log.Snapshot().ShouldBeEmpty();

        BeatAfter(430);

        stalls.Figures().Longest.ShouldBe(TimeSpan.FromMilliseconds(180), "the beat after waking is the new baseline");
    }

    [Fact]
    public void CountAGapOfExactlyThirtySecondsAsAStallNotAsSleep()
    {
        heartbeat.Beat();
        BeatAfter(30000);

        TimeSpan stall = TimeSpan.FromMilliseconds(29750);
        stalls.Figures().ShouldBe(new DurationFigures(1, stall, stall, stall));
        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalled(stall)]);
    }

    [Fact]
    public void NameTheLongestMarkedWorkInAFreeze()
    {
        heartbeat.Beat();

        heartbeat.Mark(Rows, () => clock.Advance(TimeSpan.FromMilliseconds(610)));
        heartbeat.Mark(Key, () => clock.Advance(TimeSpan.FromMilliseconds(5)));
        BeatAfter(455);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalledRunning(TimeSpan.FromMilliseconds(820), Rows, TimeSpan.FromMilliseconds(610))]);
    }

    [Fact]
    public void SayNoMarkedWorkRan()
    {
        heartbeat.Beat();
        BeatAfter(950);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalled(TimeSpan.FromMilliseconds(700))]);
    }

    [Fact]
    public void ForgetWorkMarkedBeforeAnOnTimeBeat()
    {
        heartbeat.Beat();
        heartbeat.Mark(Rows, () => clock.Advance(TimeSpan.FromMilliseconds(100)));
        BeatAfter(150);
        BeatAfter(850);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalled(TimeSpan.FromMilliseconds(600))]);
    }

    [Fact]
    public void NameTheOuterMarkOfNestedWork()
    {
        heartbeat.Beat();
        heartbeat.Mark(Key, () =>
        {
            clock.Advance(TimeSpan.FromMilliseconds(100));
            heartbeat.Mark(Rows, () => clock.Advance(TimeSpan.FromMilliseconds(500)));
            clock.Advance(TimeSpan.FromMilliseconds(50));
        });
        BeatAfter(200);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalledRunning(TimeSpan.FromMilliseconds(600), Key, TimeSpan.FromMilliseconds(650))]);
    }

    [Fact]
    public void TimeAMarkOnlySinceTheLastBeat()
    {
        heartbeat.Beat();
        heartbeat.Mark(Key, () =>
        {
            foreach (int _ in Enumerable.Range(0, 120))
            {
                BeatAfter(250);
            }

            clock.Advance(TimeSpan.FromMilliseconds(400));
        });
        BeatAfter(450);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalledRunning(TimeSpan.FromMilliseconds(600), Key, TimeSpan.FromMilliseconds(400))], "a dialog's 30 seconds are never blamed");
    }

    [Fact]
    public void NameWorkBegunAndEndedOutsideAMark()
    {
        heartbeat.Beat();
        heartbeat.Mark(Key, () => clock.Advance(TimeSpan.FromMilliseconds(5)));

        heartbeat.Begin(Drawing);
        clock.Advance(TimeSpan.FromMilliseconds(840));
        TimeSpan took = heartbeat.End();
        BeatAfter(305);

        took.ShouldBe(TimeSpan.FromMilliseconds(840));
        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalledRunning(TimeSpan.FromMilliseconds(900), Drawing, TimeSpan.FromMilliseconds(840))]);
    }

    [Fact]
    public void NestABeginInsideAMark()
    {
        heartbeat.Beat();
        heartbeat.Mark(Key, () =>
        {
            clock.Advance(TimeSpan.FromMilliseconds(100));
            heartbeat.Begin(Drawing);
            clock.Advance(TimeSpan.FromMilliseconds(500));
            heartbeat.End();
            clock.Advance(TimeSpan.FromMilliseconds(50));
        });
        BeatAfter(200);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalledRunning(TimeSpan.FromMilliseconds(600), Key, TimeSpan.FromMilliseconds(650))]);
    }

    [Fact]
    public void TimeAnEndOnlySinceTheLastBeat()
    {
        heartbeat.Beat();
        heartbeat.Begin(Drawing);
        BeatAfter(250);
        clock.Advance(TimeSpan.FromMilliseconds(120));

        heartbeat.End().ShouldBe(TimeSpan.FromMilliseconds(120));
    }

    [Fact]
    public void BeginAndEndWithoutAllocating()
    {
        heartbeat.Beat();

        Allocations.Of(() =>
        {
            heartbeat.Begin(Drawing);
            heartbeat.End();
        }).ShouldBe(0);
    }

    private void BeatAfter(int milliseconds)
    {
        clock.Advance(TimeSpan.FromMilliseconds(milliseconds));
        heartbeat.Beat();
    }
}