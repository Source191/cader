namespace Source191.Cader.TestDoubles;

/// <summary>
/// Keeps every report in the order it was made, from any thread, so a fact can read what a call reported as well as what
/// it returned, and wait for a report without sleeping; one a fact never reads stands for a caller that ignores the progress.
/// </summary>
public sealed class RecordedProgress<T> : IProgress<T>
{
    private readonly Lock gate = new();
    private readonly List<T> reports = [];
    private readonly List<(Func<T, bool> Matches, TaskCompletionSource Reached)> waiters = [];

    public IReadOnlyList<T> Reports
    {
        get
        {
            lock (gate)
            {
                return [.. reports];
            }
        }
    }

    public void Report(T value)
    {
        lock (gate)
        {
            reports.Add(value);
            foreach ((Func<T, bool> matches, TaskCompletionSource reached) in waiters.Where(waiter => waiter.Matches(value)))
            {
                reached.TrySetResult();
            }
        }
    }

    /// <summary>Done once a matching report has been made, before this call or after it.</summary>
    public Task WhenReported(Func<T, bool> matches)
    {
        lock (gate)
        {
            TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
            if (reports.Any(matches))
            {
                reached.TrySetResult();
            }

            waiters.Add((matches, reached));

            return reached.Task;
        }
    }
}
