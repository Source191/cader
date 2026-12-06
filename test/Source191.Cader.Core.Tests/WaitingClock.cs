using Microsoft.Extensions.Time.Testing;

namespace Source191.Cader.Core.Tests;

/// <summary>
/// A fake clock that says when code first starts waiting on it and for how long, so a fact can tell a wait from no wait
/// without a fixed wait of its own.
/// </summary>
public sealed class WaitingClock(DateTimeOffset start) : FakeTimeProvider(start)
{
    private readonly TaskCompletionSource<TimeSpan> firstWait = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<TimeSpan> FirstWaitAsync() => firstWait.Task;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        firstWait.TrySetResult(dueTime);

        return base.CreateTimer(callback, state, dueTime, period);
    }
}