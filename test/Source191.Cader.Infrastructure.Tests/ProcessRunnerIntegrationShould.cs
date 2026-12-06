using System.ComponentModel;
using Source191.Cader.Adapters.Processes;
using Source191.Cader.Ports;
using System.Diagnostics;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>
/// Runs real child processes. The Claude Code check skips cleanly when the CLI is not installed.
/// </summary>
[Trait("Category", "Integration")]
[Collection("Machine-wide pings")]
public sealed class ProcessRunnerIntegrationShould
{
    private readonly ProcessRunner runner = new(TimeSpan.FromMinutes(1));

    [Fact]
    public async Task CaptureStandardOutputAndTheExitCode()
    {
        ProcessRequest request = new("cmd.exe", ["/c", "echo hello from the runner"], WorkingFolder.Inherit);

        ProcessResult result = await runner.RunAsync(request, TestContext.Current.CancellationToken);

        result.ExitCode.ShouldBe(0);
        result.StandardOutput.Trim().ShouldBe("hello from the runner");
    }

    [Fact]
    public async Task EndAChildThatOutlivesTheLimitAndReportIt()
    {
        ProcessRunner limited = new(TimeSpan.FromSeconds(1));
        DateTime began = DateTime.Now.AddSeconds(-1);
        ProcessRequest request = new("cmd.exe", ["/c", "ping -n 30 127.0.0.1"], WorkingFolder.Inherit);
        Stopwatch watch = Stopwatch.StartNew();

        ProcessTimedOutException timedOut = await Should.ThrowAsync<ProcessTimedOutException>(() => limited.RunAsync(request, TestContext.Current.CancellationToken));

        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(5));
        timedOut.Message.ShouldBe("cmd.exe did not finish within 1 second and was ended");
        timedOut.FileName.ShouldBe("cmd.exe");
        timedOut.Limit.ShouldBe(TimeSpan.FromSeconds(1));
        PingsStartedSince(began).ShouldBeEmpty();
    }

    [Fact]
    public async Task EndAChildWhenItsCallerCancels()
    {
        DateTime began = DateTime.Now.AddSeconds(-1);
        ProcessRequest request = new("cmd.exe", ["/c", "ping -n 30 127.0.0.1"], WorkingFolder.Inherit);
        using CancellationTokenSource cancel = new(TimeSpan.FromMilliseconds(200));
        Stopwatch watch = Stopwatch.StartNew();

        await Should.ThrowAsync<OperationCanceledException>(() => runner.RunAsync(request, cancel.Token));

        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(5));
        PingsStartedSince(began).ShouldBeEmpty();
    }

    /// <summary>
    /// The inner cmd starts a ping with <c>start /b</c> and exits at once, so the tree kill cannot reach that orphan and it
    /// holds the output pipe past the five-second wait; the readers are then disposed with their reads still pending.
    /// </summary>
    [Fact]
    public async Task LeaveNoUnobservedFaultWhenAnOrphanHoldsAPipePastTheLimit()
    {
        ProcessRunner limited = new(TimeSpan.FromSeconds(1));
        DateTime began = DateTime.Now.AddSeconds(-1);
        ProcessRequest request = new("cmd.exe", ["/c", "cmd /c start /b ping -n 9 127.0.0.1 & ping -n 30 127.0.0.1"], WorkingFolder.Inherit);
        List<Exception> unobserved = [];
        EventHandler<UnobservedTaskExceptionEventArgs> record = (_, arguments) => unobserved.Add(arguments.Exception);
        TaskScheduler.UnobservedTaskException += record;
        try
        {
            Stopwatch watch = Stopwatch.StartNew();

            await Should.ThrowAsync<ProcessTimedOutException>(() => limited.RunAsync(request, TestContext.Current.CancellationToken));

            watch.Elapsed.ShouldBeInRange(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(7.5), "the five-second wait for the pipes timed out, and disposing the readers did not wait for the orphan");
            List<int> orphans = PingsStartedSince(began);
            orphans.ShouldNotBeEmpty("the orphan still holds the pipe as the run returns");
            foreach (int orphan in orphans)
            {
                await WaitForExitAsync(orphan);
            }

            // The pending reads end only after the orphan exits, so they are given a moment to end before the settle.
            await Task.Delay(TimeSpan.FromMilliseconds(500), TestContext.Current.CancellationToken);
            HandleCounts.Settled();
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= record;
        }

        unobserved.ShouldBeEmpty();
    }

    /// <summary>The leak left both output pipes of each run open, about 100 handles over 50 runs; a fixed runner leaves none a collection does not reclaim.</summary>
    [Fact]
    public async Task CloseTheOutputPipesOfEveryCapturedRun()
    {
        ProcessRequest request = new("cmd.exe", ["/c", "echo handles"], WorkingFolder.Inherit);
        await runner.RunAsync(request, TestContext.Current.CancellationToken);
        int before = HandleCounts.Settled();

        for (int run = 0; run < 50; run++)
        {
            await runner.RunAsync(request, TestContext.Current.CancellationToken);
        }

        (HandleCounts.Settled() - before).ShouldBeLessThan(25);
    }

    /// <summary>Waits for a process to end; one that has already gone has nothing to wait for.</summary>
    private static async Task WaitForExitAsync(int processId)
    {
        if (!Process.TryGetProcessById(processId, out Process? running))
        {
            return;
        }

        using (running)
        {
            await running.WaitForExitAsync(TestContext.Current.CancellationToken);
        }
    }

    /// <summary>The ids of the pings started since <paramref name="began"/>; every process read to find them is disposed here.</summary>
    private static List<int> PingsStartedSince(DateTime began)
    {
        Thread.Sleep(500);
        List<int> started = [];
        foreach (Process ping in Process.GetProcessesByName("ping"))
        {
            using (ping)
            {
                if (ping.StartTime >= began)
                {
                    started.Add(ping.Id);
                }
            }
        }

        return started;
    }

    [Fact]
    public async Task CaptureStandardErrorAndANonZeroExitCode()
    {
        ProcessRequest request = new("cmd.exe", ["/c", "echo oops 1>&2 & exit 3"], WorkingFolder.Inherit);

        ProcessResult result = await runner.RunAsync(request, TestContext.Current.CancellationToken);

        result.ExitCode.ShouldBe(3);
        result.StandardError.Trim().ShouldBe("oops");
    }

    [Fact]
    public async Task RunTheWorkingDirectoryTheRequestNames()
    {
        string temporary = Path.GetTempPath().TrimEnd('\\');
        ProcessRequest request = new("cmd.exe", ["/c", "cd"], new WorkingFolder.At(temporary));

        ProcessResult result = await runner.RunAsync(request, TestContext.Current.CancellationToken);

        result.StandardOutput.Trim().ShouldBe(temporary, StringCompareShould.IgnoreCase);
    }

    [Fact]
    public async Task RunAnInheritingChildInItsOwnFolder()
    {
        ProcessRequest request = new("cmd.exe", ["/c", "cd"], WorkingFolder.Inherit);

        ProcessResult result = await runner.RunAsync(request, TestContext.Current.CancellationToken);

        result.StandardOutput.Trim().ShouldBe(Environment.CurrentDirectory.TrimEnd('\\'), StringCompareShould.IgnoreCase);
    }

    /// <summary>GIT_TERMINAL_PROMPT is one InheritedEnvironment drops, so a value set here reaches the child only if the request's own is set after the drop.</summary>
    [Fact]
    public async Task GiveACapturedChildTheVariablesItsRequestSetsAfterTheDrop()
    {
        string? previous = Environment.GetEnvironmentVariable("GIT_TERMINAL_PROMPT");
        Environment.SetEnvironmentVariable("GIT_TERMINAL_PROMPT", "1");
        try
        {
            ProcessRequest request = new("cmd.exe", ["/c", "echo %GIT_TERMINAL_PROMPT% %GCM_INTERACTIVE%"], WorkingFolder.Inherit)
            {
                Variables = new Dictionary<string, string> { ["GIT_TERMINAL_PROMPT"] = "0", ["GCM_INTERACTIVE"] = "false" },
            };

            ProcessResult result = await runner.RunAsync(request, TestContext.Current.CancellationToken);

            result.StandardOutput.Trim().ShouldBe("0 false");
        }
        finally
        {
            Environment.SetEnvironmentVariable("GIT_TERMINAL_PROMPT", previous);
        }
    }

    [Fact]
    public async Task DropAnInheritedVariableTheRequestDoesNotSet()
    {
        string? previous = Environment.GetEnvironmentVariable("GIT_TERMINAL_PROMPT");
        Environment.SetEnvironmentVariable("GIT_TERMINAL_PROMPT", "1");
        try
        {
            ProcessRequest request = new("cmd.exe", ["/c", "echo %GIT_TERMINAL_PROMPT%"], WorkingFolder.Inherit);

            ProcessResult result = await runner.RunAsync(request, TestContext.Current.CancellationToken);

            result.StandardOutput.Trim().ShouldBe("%GIT_TERMINAL_PROMPT%", "cmd echoes the name of a variable that is not set");
        }
        finally
        {
            Environment.SetEnvironmentVariable("GIT_TERMINAL_PROMPT", previous);
        }
    }

    /// <summary>A child that saw these would think it ran inside a Claude Code session; the config folder is the user's choice and stays.</summary>
    [Theory]
    [InlineData("CLAUDECODE", false)]
    [InlineData("CLAUDE_PID", false)]
    [InlineData("NO_COLOR", false)]
    [InlineData("CLAUDE_CODE_ENTRYPOINT", false)]
    [InlineData("Claude_Code_Ssl_Cert", false)]
    [InlineData("CLAUDE_CONFIG_DIR", true)]
    public async Task DropClaudeCodesMarkersFromAChildAndKeepItsConfigFolder(string name, bool kept)
    {
        string? previous = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, "northwind-marker");
        try
        {
            ProcessResult result = await runner.RunAsync(new ProcessRequest("cmd.exe", ["/c", $"echo %{name}%"], WorkingFolder.Inherit), TestContext.Current.CancellationToken);

            result.StandardOutput.Trim().ShouldBe(kept ? "northwind-marker" : $"%{name}%");
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, previous);
        }
    }

    [Fact]
    public async Task ThrowError267ForAWorkingFolderThatHasGone()
    {
        string gone = Path.Combine(Path.GetTempPath(), $"Northwind.Orders-gone-{Guid.NewGuid():N}");

        Win32Exception failure = await Should.ThrowAsync<Win32Exception>(() => runner.RunAsync(new ProcessRequest("cmd.exe", ["/c", "echo"], new WorkingFolder.At(gone)), TestContext.Current.CancellationToken));

        failure.NativeErrorCode.ShouldBe(267);
    }
}