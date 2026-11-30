using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Launch;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Launch;

public sealed class HereCommandRunnerShould : IDisposable
{
    private const string Claude = @"C:\Users\me\.local\bin\claude.exe";
    private const string Directory = @"C:\Users\me\source\repos\Northwind.Orders";
    private const string Started = "Starting background service…\nbackgrounded · 81cdb0f9 · Northwind.Orders (idle — send a prompt to start)\n";

    private readonly FakeProcessRunner processes = new FakeProcessRunner()
        .AnswerAll(new ProcessResult(0, "[]", string.Empty))
        .Answer(request => request.FileName == Claude && request.Arguments.Contains("--bg"), new ProcessResult(0, Started, string.Empty));
    private readonly FakeTerminalConsole console = new();
    private readonly StringWriter output = new();
    private readonly StringWriter error = new();

    private HereCommandRunner Runner
    {
        get
        {
            ClaudeCli claude = new(processes, Claude);
            GitCli git = new(processes, "git", TimeProvider.System);
            InMemoryState state = new();
            LaunchService launches = new(claude, git, new BaseUpdater(git, new BaseFetches(git, new FakeTimeProvider(Fixtures.Noon))), state, state, state, new WorktreeIncludeCopier(git), new FakeTimeProvider(Fixtures.Noon), new LaunchProgress(), new Source191.Cader.Application.Diagnostics.DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), []));

            return new HereCommandRunner(launches, new TerminalEffects(claude, console), console, output, error);
        }
    }

    [Fact]
    public async Task StartInTheFolderAttachAndExitZeroAfterTheDetach()
    {
        int exitCode = await Runner.RunAsync(Directory, new HereName.Typed("fix-tests"), "Fix the tests", CancellationToken.None);

        exitCode.ShouldBe(0);
        output.ToString().ShouldContain("Started fix-tests (81cdb0f9) in " + Directory);
        processes.CapturedRequests.Single(request => request.Arguments.Contains("--bg")).WorkingDirectory.ShouldBe(new WorkingFolder.At(Directory));
        processes.InteractiveRequests.Single().Arguments.ShouldBe(["attach", "81cdb0f9"]);
        console.Recovered.ShouldBe(1);
    }

    [Fact]
    public async Task RecoverTheConsoleWhenTheAttachThrows()
    {
        processes.OnInteractive = _ => throw new System.ComponentModel.Win32Exception("The system cannot find the file specified");

        await Should.ThrowAsync<System.ComponentModel.Win32Exception>(() => Runner.RunAsync(Directory, new HereName.Typed("fix-tests"), "Fix the tests", CancellationToken.None));

        console.Recovered.ShouldBe(1);
        console.Events.ShouldContain("return hint removed");
    }

    [Fact]
    public async Task ExitOneWithTheTrustMessageWhenTheWorkspaceIsNotTrusted()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Workspace not trusted. Run `claude` once and accept the trust prompt."));

        int exitCode = await Runner.RunAsync(Directory, new HereName.FolderName(), prompt: string.Empty, CancellationToken.None);

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain("is not trusted yet");
        processes.InteractiveRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task ExitOneWithTheMessageWhenTheStartFails()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "something broke"));

        int exitCode = await Runner.RunAsync(Directory, new HereName.FolderName(), prompt: string.Empty, CancellationToken.None);

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain("Could not start: something broke");
    }

    [Fact]
    public async Task PrintOnlyTheSentenceForARefusedName()
    {
        int exitCode = await Runner.RunAsync(Directory, new HereName.Typed("   "), prompt: string.Empty, CancellationToken.None);

        exitCode.ShouldBe(2);
        error.ToString().ShouldBe("A session name is required." + Environment.NewLine);
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task ExitTwoAndStartNothingForADashLedPrompt()
    {
        int exitCode = await Runner.RunAsync(Directory, new HereName.Typed("fix-tests"), "-fix the tests", CancellationToken.None);

        exitCode.ShouldBe(2);
        processes.CapturedRequests.ShouldBeEmpty();
        processes.InteractiveRequests.ShouldBeEmpty();
    }

    public void Dispose()
    {
        output.Dispose();
        error.Dispose();
    }
}