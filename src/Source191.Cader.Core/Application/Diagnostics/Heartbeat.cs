namespace Source191.Cader.Application.Diagnostics;

/// <summary>
/// Watches the UI thread: the console calls <see cref="Beat"/> from a timeout every <see cref="Interval"/>, and each
/// beat is judged by how late it ran after the one before. More than <see cref="Stall"/> late is counted; more than
/// <see cref="Freeze"/> is also recorded, so a sustained slowdown shows in the counts without pushing every other event
/// out of the log. A gap longer than <see cref="Sleep"/> is the machine sleeping and only sets a new baseline, as the
/// first beat does. Terminal.Gui keeps running timeouts under a modal dialog, so a dialog needs no restart. Work the
/// screen runs through <see cref="Mark"/>, or between <see cref="Begin"/> and <see cref="End"/> for work it does not call, is
/// timed since the later of its start and the last beat, and a freeze names the longest piece marked since the beat before
/// it; marks may nest, and the outer piece includes the inner ones. A freeze also gives how long the garbage collector
/// paused the process since the beat before, from <c>paused</c>, the process's total pause so far.
/// Called on the UI thread only.
/// </summary>
public sealed class Heartbeat(TimeProvider clock, Func<TimeSpan> paused, StallCounts stalls, DiagnosticLog log)
{
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(250);

    /// <summary>About where a key press starts to feel sluggish.</summary>
    public static readonly TimeSpan Stall = TimeSpan.FromMilliseconds(100);

    /// <summary>A freeze anyone notices.</summary>
    public static readonly TimeSpan Freeze = TimeSpan.FromMilliseconds(500);

    public static readonly TimeSpan Sleep = TimeSpan.FromSeconds(30);

    private readonly Stack<(CodeName Work, long Started)> open = new();
    private long previous;
    private TimeSpan pausedBefore;
    private bool beaten;
    private (CodeName Work, TimeSpan Took)? longest;

    /// <summary>Runs a piece of UI-thread work and keeps it when it is the longest marked since the last beat, so a freeze can name it.</summary>
    public void Mark(CodeName work, Action run)
    {
        Begin(work);
        try
        {
            run();
        }
        finally
        {
            End();
        }
    }

    /// <summary>Starts a piece of UI-thread work Cader does not call itself, such as Terminal.Gui's drawing; <see cref="End"/> ends the latest one begun.</summary>
    public void Begin(CodeName work) => open.Push((work, clock.GetTimestamp()));

    /// <summary>Ends the latest work begun, keeps it as <see cref="Mark"/> keeps its work, and answers how long it ran since the later of its start and the last beat.</summary>
    public TimeSpan End()
    {
        (CodeName work, long started) = open.Pop();

        // A dialog opened by the work runs its own loop and the heartbeat beats in it, so only the time since the last beat is the work's.
        TimeSpan took = clock.GetElapsedTime(Math.Max(started, previous));
        if (longest is not { } kept || took > kept.Took)
        {
            longest = (work, took);
        }

        return took;
    }

    public void Beat()
    {
        long now = clock.GetTimestamp();
        TimeSpan pausedNow = paused();
        if (beaten)
        {
            Judge(clock.GetElapsedTime(previous, now), pausedNow - pausedBefore);
        }

        longest = null;
        previous = now;
        pausedBefore = pausedNow;
        beaten = true;
    }

    private void Judge(TimeSpan gap, TimeSpan pause)
    {
        TimeSpan lateness = gap - Interval;
        if (gap > Sleep || lateness <= Stall)
        {
            return;
        }

        stalls.Add(lateness);
        if (lateness > Freeze)
        {
            log.Record(longest is { } work ? new UiThreadStalledRunning(lateness, work.Work, work.Took, pause) : new UiThreadStalled(lateness, pause));
        }
    }
}