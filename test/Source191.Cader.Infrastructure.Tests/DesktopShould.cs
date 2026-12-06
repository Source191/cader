using Source191.Cader.Adapters.Processes;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using System.ComponentModel;
using System.Globalization;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>
/// Starts real child processes to see what a started or opened program inherits and whether the call waits for it. Files
/// opened are .txt or .cmd, which every Windows install associates, because a type with no application never reaches PowerShell.
/// </summary>
[Trait("Category", "Integration")]
[Collection("Process environment")]
public sealed class DesktopShould : IDisposable
{
    private const string Pwsh = "pwsh.exe";

    private readonly string folder = Path.Combine(Path.GetTempPath(), "test-desktop-" + Guid.NewGuid().ToString("N"));
    private static readonly string[] Markers = ["CLAUDECODE", "NO_COLOR", "CLAUDE_PID", "CLAUDE_CODE_SESSION_ID"];

    private readonly Dictionary<string, string?> previousMarkers = Markers.ToDictionary(name => name, name => Environment.GetEnvironmentVariable(name));

    public DesktopShould()
    {
        Directory.CreateDirectory(folder);
        foreach (string name in Markers)
        {
            Environment.SetEnvironmentVariable(name, "1");
        }
    }

    [Fact]
    public async Task StartAProgramWithoutWaitingOrClaudeMarkers()
    {
        string report = Path.Combine(folder, "environment.txt");
        string script = $"Start-Sleep -Milliseconds 1500; Get-ChildItem env: | ForEach-Object Name | Set-Content '{report}'";

        await new Desktop(new ProcessRunner(TimeSpan.FromMinutes(1)), new ProgramLocation.Found(Pwsh)).StartAsync(new ProcessRequest("pwsh", ["-NoProfile", "-Command", script], WorkingFolder.Inherit), TestContext.Current.CancellationToken);

        File.Exists(report).ShouldBeFalse("the call returned before the child had finished");
        await WaitForAsync(report);
        string[] names = await File.ReadAllLinesAsync(report, TestContext.Current.CancellationToken);
        names.ShouldNotContain("CLAUDECODE");
        names.Select(name => name.ToUpperInvariant()).ShouldContain("PATH");
    }

    /// <summary>
    /// The noisy editor is a windowed program that attaches to its parent's console, as VS Code does, and writes to both
    /// streams before it writes its marker file, so once the marker is there anything it printed has been written. Its
    /// lines must reach neither this process's standard handles nor this process's console. The capture is searched for
    /// its lines, not checked empty, because other tests' children may share this process's handles meanwhile.
    /// </summary>
    [Fact]
    public async Task KeepAStartedProgramsOutputOffTheConsole()
    {
        string editor = Path.Combine(AppContext.BaseDirectory, "Source191.Cader.NoisyEditor.exe");
        string marker = Path.Combine(folder, "ran.txt");
        string console = Path.Combine(folder, "console.txt");

        using (StandardHandles.RedirectedTo(console))
        {
            await new Desktop(new ProcessRunner(TimeSpan.FromMinutes(1)), new ProgramLocation.Found(Pwsh)).StartAsync(new ProcessRequest(editor, [marker], WorkingFolder.Inherit), TestContext.Current.CancellationToken);
            await WaitForAsync(marker);
        }

        string written = await File.ReadAllTextAsync(console, TestContext.Current.CancellationToken);
        written.ShouldNotContain(NoisyEditor.Program.StandardOutputLine);
        written.ShouldNotContain(NoisyEditor.Program.StandardErrorLine);
        string[] consoleProcesses = (await File.ReadAllLinesAsync(marker, TestContext.Current.CancellationToken))[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        consoleProcesses.ShouldNotContain(Environment.ProcessId.ToString(CultureInfo.InvariantCulture), "the editor attached to this process's console");
    }

    /// <summary>A text file named as a program is not one, so Windows refuses to start it with no dialog, as it would a broken install.</summary>
    [Fact]
    public async Task ThrowProgramNotStartedWhenWindowsRefusesTheProgram()
    {
        string notAProgram = Path.Combine(folder, "Northwind.notes.exe");
        await File.WriteAllTextAsync(notAProgram, "not a program", TestContext.Current.CancellationToken);

        ProgramNotStartedException failure = await Should.ThrowAsync<ProgramNotStartedException>(() => new Desktop(new ProcessRunner(TimeSpan.FromMinutes(1)), new ProgramLocation.Found(Pwsh)).StartAsync(new ProcessRequest(notAProgram, [], WorkingFolder.Inherit), TestContext.Current.CancellationToken));

        failure.Reason.ShouldNotBeNullOrWhiteSpace();
        failure.Reason.ShouldNotContain(notAProgram, Case.Insensitive, "Windows' reason, not .NET's sentence naming the file");
        int.TryParse(failure.Reason, NumberStyles.Integer, CultureInfo.InvariantCulture, out _).ShouldBeFalse("Windows' sentence, not its bare error code");
    }

    [Theory]
    [InlineData("Northwind & Co's tools")]
    [InlineData("100% ^ (a) !x! ;,= \"q\"")]
    public async Task HandAFolderWithShellCharactersOverAsOneArgument(string name)
    {
        string editor = Path.Combine(AppContext.BaseDirectory, "Source191.Cader.NoisyEditor.exe");
        string report = Path.Combine(folder, "arguments.txt");
        string target = Path.Combine(folder, name);

        await new Desktop(new ProcessRunner(TimeSpan.FromMinutes(1)), new ProgramLocation.Found(Pwsh)).StartAsync(new ProcessRequest(editor, [report, target], WorkingFolder.Inherit), TestContext.Current.CancellationToken);

        await WaitForAsync(report);
        string[] lines = await File.ReadAllLinesAsync(report, TestContext.Current.CancellationToken);
        lines.Skip(1).ShouldBe([target]);
    }

    [Fact]
    public async Task StartThroughTheGivenPowerShellInTheRequestsFolder()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));

        await new Desktop(processes, new ProgramLocation.Found(@"C:\Program Files\PowerShell\7\pwsh.exe")).StartAsync(new ProcessRequest(@"C:\Tools\Northwind.Editor.exe", [@"C:\Users\me\source\repos\Northwind.Orders"], new WorkingFolder.At(@"C:\Users\me")), TestContext.Current.CancellationToken);

        processes.CapturedRequests.Single().FileName.ShouldBe(@"C:\Program Files\PowerShell\7\pwsh.exe");
        processes.CapturedRequests.Single().WorkingDirectory.ShouldBe(new WorkingFolder.At(@"C:\Users\me"));
    }

    [Fact]
    public async Task GiveWindowsReasonForTheChildsErrorCode()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(1, string.Empty, "193\r\n"));

        ProgramNotStartedException failure = await Should.ThrowAsync<ProgramNotStartedException>(() => new Desktop(processes, new ProgramLocation.Found(Pwsh)).StartAsync(new ProcessRequest(@"C:\Tools\Northwind.Editor.exe", [], WorkingFolder.Inherit), TestContext.Current.CancellationToken));

        failure.Reason.ShouldBe(new Win32Exception(193).Message);
    }

    [Fact]
    public async Task PassTheChildsReasonOnWhenItIsNoErrorCode()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(1, string.Empty, "Exception calling \"Start\".\r\n"));

        ProgramNotStartedException failure = await Should.ThrowAsync<ProgramNotStartedException>(() => new Desktop(processes, new ProgramLocation.Found(Pwsh)).StartAsync(new ProcessRequest(@"C:\Tools\Northwind.Editor.exe", [], WorkingFolder.Inherit), TestContext.Current.CancellationToken));

        failure.Reason.ShouldBe("Exception calling \"Start\".");
    }

    [Fact]
    public async Task NameTheExitCodeWhenTheStartingChildSaysNothing()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(5, string.Empty, string.Empty));

        ProgramNotStartedException failure = await Should.ThrowAsync<ProgramNotStartedException>(() => new Desktop(processes, new ProgramLocation.Found(Pwsh)).StartAsync(new ProcessRequest(@"C:\Tools\Northwind.Editor.exe", [], WorkingFolder.Inherit), TestContext.Current.CancellationToken));

        failure.Reason.ShouldBe("PowerShell stopped with exit code 5 before Windows started it.");
    }

    [Fact]
    public async Task RefuseToStartWithoutPowerShell()
    {
        FakeProcessRunner processes = new();

        ProgramNotStartedException failure = await Should.ThrowAsync<ProgramNotStartedException>(() => new Desktop(processes, new ProgramLocation.Missing()).StartAsync(new ProcessRequest(@"C:\Tools\Northwind.Editor.exe", [], WorkingFolder.Inherit), TestContext.Current.CancellationToken));

        failure.Reason.ShouldBe("PowerShell 7 (pwsh.exe) was not found on the PATH, so nothing can be opened.");
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("plain")]
    [InlineData("Northwind & Co's tools")]
    [InlineData("100% ^ (a) !x! ;,=")]
    [InlineData("[1] é☃")]
    public async Task OpenAFileWithoutClaudeMarkers(string name)
    {
        string report = Path.Combine(folder, "environment.txt");
        string file = Path.Combine(folder, name + ".cmd");
        // The report is renamed into place once set has finished writing it, so a reader never sees half of it.
        await File.WriteAllTextAsync(file, $"@set > \"{report}.tmp\"\r\n@ren \"{report}.tmp\" \"{Path.GetFileName(report)}\"", TestContext.Current.CancellationToken);

        await new Desktop(new ProcessRunner(TimeSpan.FromMinutes(1)), new ProgramLocation.Found(Pwsh)).OpenAsync(file, TestContext.Current.CancellationToken);

        await WaitForAsync(report);
        string[] lines = await File.ReadAllLinesAsync(report, TestContext.Current.CancellationToken);
        foreach (string marker in Markers)
        {
            lines.ShouldNotContain(line => line.StartsWith(marker + "=", StringComparison.OrdinalIgnoreCase), $"{marker} reached the opened program");
        }

        lines.ShouldContain(line => line.StartsWith("PATH=", StringComparison.OrdinalIgnoreCase));
        Environment.GetEnvironmentVariable("CLAUDECODE").ShouldBe("1", "Cader's own environment is left as it was");
    }

    /// <summary>
    /// The opened program cannot finish until the test releases it, so a report before the release would mean the call
    /// had waited for it. The limits only bound a failure: if the call ever waited, the gate would never open and the
    /// cancellation would fail the test at 30 seconds instead of hanging it.
    /// </summary>
    [Fact]
    public async Task ReturnWithoutWaitingForTheOpenedProgramToEnd()
    {
        string file = Path.Combine(folder, "gated.cmd");
        string release = Path.Combine(folder, "release.txt");
        string report = Path.Combine(folder, "finished.txt");
        await File.WriteAllLinesAsync(file, GatedScript(release, report), TestContext.Current.CancellationToken);
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(30));

        await new Desktop(new ProcessRunner(TimeSpan.FromMinutes(1)), new ProgramLocation.Found(Pwsh)).OpenAsync(file, limit.Token);

        File.Exists(report).ShouldBeFalse("the opened program finished before it was released");
        await File.WriteAllTextAsync(release, "go", TestContext.Current.CancellationToken);
        await WaitForAsync(report);
    }

    [Fact]
    public async Task ThrowWithTheReasonWhenTheFileIsGone()
    {
        string gone = Path.Combine(folder, "Northwind.Orders.txt");

        ProgramNotStartedException failure = await Should.ThrowAsync<ProgramNotStartedException>(() => new Desktop(new ProcessRunner(TimeSpan.FromMinutes(1)), new ProgramLocation.Found(Pwsh)).OpenAsync(gone, TestContext.Current.CancellationToken));

        failure.Message.ShouldNotBeNullOrWhiteSpace();
        failure.Message.ShouldNotStartWith("PowerShell stopped with exit code", Case.Sensitive, "PowerShell's own reason is kept");
    }

    [Fact]
    public async Task OpenThroughTheGivenPowerShell()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));

        await new Desktop(processes, new ProgramLocation.Found(@"C:\Program Files\PowerShell\7\pwsh.exe")).OpenAsync(@"C:\Users\me\Northwind.Orders.txt", TestContext.Current.CancellationToken);

        processes.CapturedRequests.Single().FileName.ShouldBe(@"C:\Program Files\PowerShell\7\pwsh.exe");
        processes.CapturedRequests.Single().WorkingDirectory.ShouldBe(WorkingFolder.Inherit);
    }

    /// <summary>Asked before anything starts, because ShellExecute would open Windows' "How do you want to open this file?" picker instead of failing.</summary>
    [Fact]
    public async Task ThrowNoApplicationForAnUnassociatedType()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));

        NoApplicationException failure = await Should.ThrowAsync<NoApplicationException>(() => new Desktop(processes, new ProgramLocation.Found(Pwsh)).OpenAsync(@"C:\Users\me\Northwind.Orders.cadernoapp", TestContext.Current.CancellationToken));

        failure.Extension.ShouldBe(".cadernoapp");
        processes.CapturedRequests.ShouldBeEmpty("nothing was handed to Windows");
    }

    [Fact]
    public async Task NeverAskAboutTheTypeOfAnAddress()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));

        await new Desktop(processes, new ProgramLocation.Found(Pwsh)).OpenAsync("https://example.test/Northwind/pulls/42.cadernoapp", TestContext.Current.CancellationToken);

        processes.CapturedRequests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task RefuseToOpenWithoutPowerShell()
    {
        FakeProcessRunner processes = new();

        ProgramNotStartedException failure = await Should.ThrowAsync<ProgramNotStartedException>(() => new Desktop(processes, new ProgramLocation.Missing()).OpenAsync(@"C:\Users\me\Northwind.Orders.txt", TestContext.Current.CancellationToken));

        failure.Message.ShouldBe("PowerShell 7 (pwsh.exe) was not found on the PATH, so nothing can be opened.");
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task PassTheChildsReasonOn()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(1, string.Empty, "Cannot find the file.\r\n"));

        ProgramNotStartedException failure = await Should.ThrowAsync<ProgramNotStartedException>(() => new Desktop(processes, new ProgramLocation.Found(Pwsh)).OpenAsync(@"C:\Users\me\Northwind.Orders.txt", TestContext.Current.CancellationToken));

        failure.Message.ShouldBe("Cannot find the file.");
    }

    [Fact]
    public async Task NameTheExitCodeWhenTheChildSaysNothing()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(5, string.Empty, string.Empty));

        ProgramNotStartedException failure = await Should.ThrowAsync<ProgramNotStartedException>(() => new Desktop(processes, new ProgramLocation.Found(Pwsh)).OpenAsync(@"C:\Users\me\Northwind.Orders.txt", TestContext.Current.CancellationToken));

        failure.Message.ShouldBe("PowerShell stopped with exit code 5 before Windows opened it.");
    }

    public void Dispose()
    {
        foreach ((string name, string? value) in previousMarkers)
        {
            Environment.SetEnvironmentVariable(name, value);
        }

        Directory.Delete(folder, recursive: true);
    }

    /// <summary>A .cmd that waits for the release file, then writes the report; it ends early once the test's folder has gone, so a failed test leaves nothing running.</summary>
    private string[] GatedScript(string release, string report)
    {
        return
        [
            "@echo off",
            ":wait",
            $"if exist \"{release}\" goto done",
            $"if not exist \"{folder}\" exit /b",
            "ping -n 2 127.0.0.1 > nul",
            "goto wait",
            ":done",
            $"echo done > \"{report}\"",
        ];
    }

    /// <summary>Returns as soon as the file is there; the 30 seconds only bound a child that never writes it, on however slow a runner.</summary>
    private static async Task WaitForAsync(string file)
    {
        for (int attempt = 0; attempt < 300 && !File.Exists(file); attempt++)
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        File.Exists(file).ShouldBeTrue($"{Path.GetFileName(file)} never appeared within 30 seconds");
        await Task.Delay(200, TestContext.Current.CancellationToken);
    }
}