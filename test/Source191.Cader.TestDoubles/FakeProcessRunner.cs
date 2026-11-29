using Source191.Cader.Ports;

namespace Source191.Cader.TestDoubles;

/// <summary>
/// Records every process request and answers captured runs with canned results, newest rule first. Each run yields
/// once, like a real process, so callers that overlap really do overlap; the lists are guarded for that reason.
/// </summary>
public sealed class FakeProcessRunner : IProcessRunner
{
    private readonly Lock gate = new();
    private readonly List<Rule> rules = [];
    private readonly List<Failure> failures = [];
    private readonly List<ProcessRequest> captured = [];
    private readonly List<ProcessRequest> interactive = [];
    private Exception? failure;

    public IReadOnlyList<ProcessRequest> CapturedRequests
    {
        get
        {
            lock (gate)
            {
                return [.. captured];
            }
        }
    }

    public IReadOnlyList<ProcessRequest> InteractiveRequests
    {
        get
        {
            lock (gate)
            {
                return [.. interactive];
            }
        }
    }

    public int InteractiveExitCode { get; set; }

    /// <summary>Called as each interactive run starts, so a test can put it in order with other fakes' records.</summary>
    public Action<ProcessRequest> OnInteractive { get; set; } = _ => { };

    /// <summary>Called as each captured run starts, so a test can make it take time on a fake clock.</summary>
    public Action<ProcessRequest> OnRun { get; set; } = _ => { };

    /// <summary>
    /// Awaited first as each captured run starts, before it yields: its synchronous part runs on the caller's path, so a
    /// test can count the runs started the moment the caller returns its task, and hold a run open until it says.
    /// </summary>
    public Func<ProcessRequest, Task> WhileRunning { get; set; } = _ => Task.CompletedTask;

    /// <summary>Called as each captured run ends, answered or thrown, so a test can count the runs going at once.</summary>
    public Action<ProcessRequest> OnEnded { get; set; } = _ => { };

    public FakeProcessRunner Answer(Func<ProcessRequest, bool> matches, ProcessResult result)
    {
        rules.Insert(0, new Rule(matches, new Queue<ProcessResult>([result])));
        return this;
    }

    public FakeProcessRunner AnswerAll(ProcessResult result)
    {
        return Answer(_ => true, result);
    }

    /// <summary>Answers matching requests with each result in turn, repeating the last one.</summary>
    public FakeProcessRunner AnswerInTurn(Func<ProcessRequest, bool> matches, params ProcessResult[] results)
    {
        rules.Insert(0, new Rule(matches, new Queue<ProcessResult>(results)));
        return this;
    }

    /// <summary>Makes every captured run throw this, as a program that cannot be started does.</summary>
    public FakeProcessRunner Fail(Exception exception)
    {
        failure = exception;
        return this;
    }

    /// <summary>Makes matching captured runs throw this, as a run the time limit ends does; checked before any answer.</summary>
    public FakeProcessRunner Throw(Func<ProcessRequest, bool> matches, Exception exception)
    {
        failures.Insert(0, new Failure(matches, exception));
        return this;
    }

    public async Task<ProcessResult> RunAsync(ProcessRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await WhileRunning(request);
            await Task.Yield();
            OnRun(request);
            lock (gate)
            {
                captured.Add(request);
                Exception? thrown = failure ?? failures.FirstOrDefault(rule => rule.Matches(request))?.Exception;
                if (thrown is not null)
                {
                    throw thrown;
                }

                return rules.First(rule => rule.Matches(request)).Next();
            }
        }
        finally
        {
            OnEnded(request);
        }
    }

    public Task<int> RunInteractiveAsync(ProcessRequest request, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            interactive.Add(request);
        }

        OnInteractive(request);
        return Task.FromResult(InteractiveExitCode);
    }

    private sealed record Failure(Func<ProcessRequest, bool> Matches, Exception Exception);

    private sealed class Rule(Func<ProcessRequest, bool> matches, Queue<ProcessResult> results)
    {
        public bool Matches(ProcessRequest request)
        {
            return matches(request);
        }

        public ProcessResult Next()
        {
            return results.Count > 1 ? results.Dequeue() : results.Peek();
        }
    }
}