using Source191.Cader.Ports;

namespace Source191.Cader.TestDoubles;

/// <summary>Keeps every diagnostic line written to it, in place of the log file.</summary>
public sealed class RecordingSink : IDiagnosticSink
{
    private readonly Lock gate = new();
    private readonly List<string> lines = [];
    private readonly List<(Func<string, bool> Matches, TaskCompletionSource Written)> waiters = [];

    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (gate)
            {
                return [.. lines];
            }
        }
    }

    /// <summary>Done once a matching line is written, so a test can act the moment a part's line is out.</summary>
    public Task WhenWritten(Func<string, bool> matches)
    {
        lock (gate)
        {
            TaskCompletionSource written = new(TaskCreationOptions.RunContinuationsAsynchronously);
            waiters.Add((matches, written));
            if (lines.Any(matches))
            {
                written.TrySetResult();
            }

            return written.Task;
        }
    }

    public void Write(string line)
    {
        lock (gate)
        {
            lines.Add(line);
            foreach ((Func<string, bool> Matches, TaskCompletionSource Written) waiter in waiters.Where(waiter => waiter.Matches(line)))
            {
                waiter.Written.TrySetResult();
            }
        }
    }
}