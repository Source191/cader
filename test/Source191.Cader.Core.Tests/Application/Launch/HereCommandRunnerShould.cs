using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;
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
    private readonly InMemoryState state = new();
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);

    private LaunchDrafts Drafts => new(state, clock, new Source191.Cader.Application.Diagnostics.DiagnosticLog(clock, []));

    private HereCommandRunner Runner
    {
        get
        {
            ClaudeCli claude = new(processes, Claude);
            GitCli git = new(processes, "git", TimeProvider.System);
            LaunchService launches = new(claude, git, new BaseUpdater(git, new BaseFetches(git, clock)), state, state, state, new WorktreeIncludeCopier(git), clock, new LaunchProgress(), new Source191.Cader.Application.Diagnostics.DiagnosticLog(clock, []));

            return new HereCommandRunner(launches, Drafts, new TerminalEffects(claude, console), console, output, error);
        }
    }

    [Fact]
    public async Task StartInTheFolderAttachAndExitZeroAfterTheDetach()
    {
        int exitCode = await Runner.RunAsync(Directory, new HereName.Typed("fix-tests"), "Fix the tests", description: string.Empty, CancellationToken.None);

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

        await Should.ThrowAsync<System.ComponentModel.Win32Exception>(() => Runner.RunAsync(Directory, new HereName.Typed("fix-tests"), "Fix the tests", description: string.Empty, CancellationToken.None));

        console.Recovered.ShouldBe(1);
        console.Events.ShouldContain("return hint removed");
    }

    [Fact]
    public async Task ExitOneWithTheTrustMessageWhenTheWorkspaceIsNotTrusted()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Workspace not trusted. Run `claude` once and accept the trust prompt."));

        int exitCode = await Runner.RunAsync(Directory, new HereName.FolderName(), prompt: string.Empty, description: string.Empty, CancellationToken.None);

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain("is not trusted yet");
        processes.InteractiveRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task ExitOneWithTheMessageWhenTheStartFails()
    {
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "something broke"));

        int exitCode = await Runner.RunAsync(Directory, new HereName.FolderName(), prompt: string.Empty, description: string.Empty, CancellationToken.None);

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain("Could not start: something broke");
    }

    [Fact]
    public async Task PrintOnlyTheSentenceForARefusedName()
    {
        int exitCode = await Runner.RunAsync(Directory, new HereName.Typed("   "), prompt: string.Empty, description: string.Empty, CancellationToken.None);

        exitCode.ShouldBe(2);
        error.ToString().ShouldBe("A session name is required." + Environment.NewLine);
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task ExitTwoAndStartNothingForADashLedPrompt()
    {
        int exitCode = await Runner.RunAsync(Directory, new HereName.Typed("fix-tests"), "-fix the tests", description: string.Empty, CancellationToken.None);

        exitCode.ShouldBe(2);
        processes.CapturedRequests.ShouldBeEmpty();
        processes.InteractiveRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task RecordTheDescriptionGiven()
    {
        await Runner.RunAsync(Directory, new HereName.Typed("fix-tests"), string.Empty, "Flaky orders suite", CancellationToken.None);

        (await state.ReadDescriptionsAsync()).ShouldHaveSingleItem().Description.Value.ShouldBe("Flaky orders suite");
    }

    [Fact]
    public async Task StartTheDraftInItsDirectoryForgetItAndAttach()
    {
        DraftId id = await DraftAsync();

        int exitCode = await Runner.RunDraftAsync(id.Value, CancellationToken.None);

        exitCode.ShouldBe(0);
        ProcessRequest start = processes.CapturedRequests.Single(request => request.Arguments.Contains("--bg"));
        start.WorkingDirectory.ShouldBe(new WorkingFolder.At(Worktree));
        start.Arguments.ShouldContain("fix-tests");
        start.Arguments[^1].ShouldBe("Fix the flaky orders tests");
        (await state.ReadDescriptionsAsync()).ShouldHaveSingleItem().Description.Value.ShouldBe("Flaky orders suite");
        processes.InteractiveRequests.Single().Arguments.ShouldBe(["attach", "81cdb0f9"]);
        (await state.ReadDraftsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task KeepTheDraftWhenTheWorkspaceIsStillNotTrusted()
    {
        DraftId id = await DraftAsync();
        processes.Answer(request => request.Arguments.Contains("--bg"), new ProcessResult(1, string.Empty, "Workspace not trusted. Run `claude` once and accept the trust prompt."));

        int exitCode = await Runner.RunDraftAsync(id.Value, CancellationToken.None);

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain("is not trusted yet");
        (await state.ReadDraftsAsync()).ShouldHaveSingleItem().Id.ShouldBe(id);
    }

    [Fact]
    public async Task KeepTheDraftWhenItsTextIsRefused()
    {
        DraftId id = await DraftAsync("-fix the tests");

        int exitCode = await Runner.RunDraftAsync(id.Value, CancellationToken.None);

        exitCode.ShouldBe(2);
        processes.CapturedRequests.ShouldBeEmpty();
        (await state.ReadDraftsAsync()).ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData("0f8fad5bd9cb469fa16570867728950e")]
    [InlineData("not-a-draft")]
    public async Task SayADraftThatIsGoneIsGone(string id)
    {
        int exitCode = await Runner.RunDraftAsync(id, CancellationToken.None);

        exitCode.ShouldBe(1);
        error.ToString().ShouldBe(Wording.DraftGone + Environment.NewLine);
        processes.CapturedRequests.ShouldBeEmpty();
    }

    private const string Worktree = @"C:\Users\me\source\worktrees\Northwind.Orders-fix-tests";

    private async Task<DraftId> DraftAsync(string prompt = "Fix the flaky orders tests")
    {
        LaunchDraft draft = new(DraftId.New(), FolderPath.From(Directory), FolderPath.From(Worktree), "fix-tests", "Flaky orders suite", prompt, LaunchMode.NewWorktree, WorktreeBase.RemoteDefault, BeforeBranching.Fetch, Fixtures.Noon);
        await state.WriteDraftAsync(draft);

        return draft.Id;
    }

    public void Dispose()
    {
        output.Dispose();
        error.Dispose();
    }
}