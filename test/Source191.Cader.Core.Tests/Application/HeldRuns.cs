using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>
/// Records every git run as it starts and ends and holds the matching ones open, each under its key (its folder unless
/// the fact names another), until the test opens them, so a fact can count what has started, and the most runs going at
/// once, without sleeping.
/// </summary>
internal sealed class HeldRuns(Func<ProcessRequest, bool> held, Func<ProcessRequest, string> keyOf)
{
    private readonly Lock gate = new();
    private readonly List<ProcessRequest> started = [];
    private readonly List<ProcessRequest> ended = [];
    private readonly Dictionary<string, TaskCompletionSource> holds = [];
    private readonly List<Waiter> waiters = [];
    private bool allOpen;
    private int running;
    private int mostAtOnce;

    public HeldRuns(Func<ProcessRequest, bool> held)
        : this(held, FolderOf)
    {
    }

    /// <summary>The most runs that were going at once since the fact began.</summary>
    public int MostAtOnce
    {
        get
        {
            lock (gate)
            {
                return mostAtOnce;
            }
        }
    }

    /// <summary>Watches and holds that runner's runs from now on.</summary>
    public void Attach(FakeProcessRunner processes)
    {
        processes.WhileRunning = WhileRunning;
        processes.OnEnded = Ended;
    }

    public int CountStarted(Func<ProcessRequest, bool> matches)
    {
        lock (gate)
        {
            return started.Count(matches);
        }
    }

    public Task WhenStarted(Func<ProcessRequest, bool> matches, int count)
    {
        return WhenSeen(started, matches, count);
    }

    /// <summary>Done once that many matching runs have ended, so a fact can let runs finish in the order it chooses.</summary>
    public Task WhenEnded(Func<ProcessRequest, bool> matches, int count)
    {
        return WhenSeen(ended, matches, count);
    }

    /// <summary>Opens each key in turn, letting its runs end before the next is opened.</summary>
    public async Task OpenInTurn(Func<ProcessRequest, bool> matches, params string[] keys)
    {
        foreach (string key in keys)
        {
            Open(key);
            await WhenEnded(request => matches(request) && keyOf(request) == key, 1).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Lets the runs held under that key go on, and any that start under it later.</summary>
    public void Open(string key)
    {
        lock (gate)
        {
            HoldOf(key).TrySetResult();
        }
    }

    public void OpenAll()
    {
        lock (gate)
        {
            allOpen = true;
            foreach (TaskCompletionSource hold in holds.Values)
            {
                hold.TrySetResult();
            }
        }
    }

    private Task WhileRunning(ProcessRequest request)
    {
        lock (gate)
        {
            started.Add(request);
            running++;
            mostAtOnce = Math.Max(mostAtOnce, running);
            Notify();

            return held(request) ? HoldOf(keyOf(request)).Task : Task.CompletedTask;
        }
    }

    private void Ended(ProcessRequest request)
    {
        lock (gate)
        {
            ended.Add(request);
            running--;
            Notify();
        }
    }

    private Task WhenSeen(List<ProcessRequest> seen, Func<ProcessRequest, bool> matches, int count)
    {
        lock (gate)
        {
            Waiter waiter = new(seen, matches, count, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
            waiters.Add(waiter);
            Notify();

            return waiter.Reached.Task;
        }
    }

    private void Notify()
    {
        foreach (Waiter waiter in waiters.Where(waiter => waiter.Seen.Count(waiter.Matches) >= waiter.Count))
        {
            waiter.Reached.TrySetResult();
        }
    }

    private static string FolderOf(ProcessRequest request)
    {
        return request.WorkingDirectory is WorkingFolder.At at ? at.Path : string.Empty;
    }

    private TaskCompletionSource HoldOf(string key)
    {
        if (!holds.TryGetValue(key, out TaskCompletionSource? hold))
        {
            hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            holds[key] = hold;
        }

        if (allOpen)
        {
            hold.TrySetResult();
        }

        return hold;
    }

    private sealed record Waiter(List<ProcessRequest> Seen, Func<ProcessRequest, bool> Matches, int Count, TaskCompletionSource Reached);
}