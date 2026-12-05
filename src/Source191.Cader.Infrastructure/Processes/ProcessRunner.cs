using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Diagnostics;
using System.Text;

namespace Source191.Cader.Adapters.Processes;

/// <summary>
/// Runs child processes with System.Diagnostics.Process. Captured runs redirect output; interactive runs
/// inherit the console so the child owns the terminal until it exits.
/// </summary>
public sealed class ProcessRunner(TimeSpan limit) : IProcessRunner
{
    public async Task<ProcessResult> RunAsync(ProcessRequest request, CancellationToken cancellationToken)
    {
        using Process process = new();
        process.StartInfo = StartInfo(request, capture: true);
        process.Start();

        // Disposing the Process leaves a stream the caller has read open, so the readers are disposed here
        // (https://learn.microsoft.com/dotnet/api/system.diagnostics.process.close).
        using StreamReader outputReader = process.StandardOutput;
        using StreamReader errorReader = process.StandardError;

        // The reads ignore the caller's token on purpose: cancelling them would fault them while the child still runs.
        // The wait below honours the token, kills the child, and the pipes then close so the reads end.
        Task<string> standardOutput = outputReader.ReadToEndAsync(CancellationToken.None);
        Task<string> standardError = errorReader.ReadToEndAsync(CancellationToken.None);
        using CancellationTokenSource timeout = new(limit);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            await process.WaitForExitAsync(linked.Token);
        }
        catch (OperationCanceledException)
        {
            await EndAsync(process, standardOutput, standardError);
            cancellationToken.ThrowIfCancellationRequested();

            throw new ProcessTimedOutException(Path.GetFileName(request.FileName), limit);
        }

        return new ProcessResult(process.ExitCode, await standardOutput, await standardError);
    }

    /// <summary>Ends the child and its descendants, then waits for the pipes to close; one already gone, or a descendant that cannot be ended, is not an error.</summary>
    private static async Task EndAsync(Process process, Task<string> standardOutput, Task<string> standardError)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or AggregateException)
        {
            // Already exited, or a descendant refused: the exception that follows still reports the outcome.
        }

        try
        {
            await Task.WhenAll(standardOutput, standardError).WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (TimeoutException)
        {
            // A descendant that survived still holds a pipe open; the output is no longer wanted.
        }
    }

    public async Task<int> RunInteractiveAsync(ProcessRequest request, CancellationToken cancellationToken)
    {
        using Process process = new();
        process.StartInfo = StartInfo(request, capture: false);
        process.Start();
        await process.WaitForExitAsync(cancellationToken);

        return process.ExitCode;
    }

    /// <summary>
    /// The empty string is
    /// <see href="https://learn.microsoft.com/dotnet/api/system.diagnostics.processstartinfo.workingdirectory">ProcessStartInfo's
    /// own "start in this process's folder"</see>.
    /// </summary>
    private static string FolderOf(WorkingFolder folder) => folder switch
    {
        WorkingFolder.Inherited => string.Empty,
        WorkingFolder.At at => at.Path,
    };

    internal static ProcessStartInfo StartInfo(ProcessRequest request, bool capture)
    {
        // Redirected streams decode with the console code page unless told otherwise; Claude Code prints UTF-8
        // (its start line uses a middle dot), so both streams are read as UTF-8
        // (https://learn.microsoft.com/dotnet/api/system.diagnostics.processstartinfo.standardoutputencoding).
        ProcessStartInfo startInfo = new(request.FileName)
        {
            UseShellExecute = false,
            // A captured child (git, claude --json) must never get a console window of its own,
            // which would take the focus from the terminal; an interactive child owns the current console instead
            // (https://learn.microsoft.com/dotnet/api/system.diagnostics.processstartinfo.createnowindow).
            CreateNoWindow = capture,
            RedirectStandardOutput = capture,
            RedirectStandardError = capture,
            StandardOutputEncoding = capture ? Encoding.UTF8 : null,
            StandardErrorEncoding = capture ? Encoding.UTF8 : null,
            WorkingDirectory = FolderOf(request.WorkingDirectory),
        };
        foreach (string argument in request.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        foreach (string name in startInfo.Environment.Where(variable => InheritedEnvironment.ShouldDrop(variable.Key, variable.Value ?? string.Empty, SetForTheAccount)).Select(variable => variable.Key).ToList())
        {
            startInfo.Environment.Remove(name);
        }

        // After the drop, so a variable the request sets on purpose (a fetch's GIT_TERMINAL_PROMPT=0) is not dropped with the inherited one.
        foreach ((string name, string value) in request.Variables)
        {
            startInfo.Environment[name] = value;
        }

        return startInfo;
    }

    /// <summary>The value the user's own environment, or else the machine's, gives a variable; empty when neither sets it.</summary>
    private static string SetForTheAccount(string name) => Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User) ?? Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Machine) ?? string.Empty;
}