using Source191.Cader.Adapters.Claude;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using static Source191.Cader.Core.Tests.Application.Actions.SessionTestData;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class AdoptSessionHandlerShould
{
    private readonly FakeProcessRunner processes = Processes();
    private readonly FakeProcessRegistry processTable = new FakeProcessRegistry().Running(4242, Fixtures.Noon);
    private readonly FakeTranscripts transcripts = new FakeTranscripts().WithMessages(SessionId.From("sess-9"));

    private AdoptSessionHandler Handler => new(new ClaudeCli(processes, Claude), processTable, transcripts);

    [Fact]
    public async Task AdoptAnInteractiveSessionByEndingItsProcessAndResumingItUnderTheSupervisor()
    {
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(0, "backgrounded · 81cdb0f9 · repos-31", string.Empty));

        Outcome message = await Handler.HandleAsync(new AdoptSession(SessionTestData.Terminal("repos-31", 4242)), CancellationToken.None);

        processTable.Terminated.ShouldBe([4242]);
        ProcessRequest resume = processes.CapturedRequests.Single(request => request.Arguments.Contains("--resume"));
        resume.WorkingDirectory.ShouldBe(new WorkingFolder.At(Repository));
        resume.WithoutTitleSettings().ShouldBe(["--bg", "--resume", "sess-9", "-n", "repos-31"]);
        message.ShouldBe(new AdoptSessionOutcome.Moved(Listed.As("repos-31"), TabClosed: false));
    }

    [Fact]
    public async Task ReportTheTabKeptWhenClaudeWasTheTabsRootProcess()
    {
        processTable.InTree(1, "WindowsTerminal", 0, Fixtures.Noon.AddHours(-1)).InTree(4242, "claude", 1);
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(0, "backgrounded · 81cdb0f9 · repos-31", string.Empty));

        Outcome message = await Handler.HandleAsync(new AdoptSession(SessionTestData.Terminal("repos-31", 4242)), CancellationToken.None);

        processTable.Terminated.ShouldBe([4242]);
        processTable.EndedCleanly.ShouldBeEmpty();
        message.ShouldBe(new AdoptSessionOutcome.Moved(Listed.As("repos-31"), TabClosed: false));
    }

    [Fact]
    public async Task ResumeAListedNameThatIsNotASessionNameUnnamed()
    {
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(0, "backgrounded · 81cdb0f9 · repos-31", string.Empty));

        await Handler.HandleAsync(new AdoptSession(SessionTestData.Terminal(" ", 4242)), CancellationToken.None);

        processes.CapturedRequests.Single(request => request.Arguments.Contains("--resume")).WithoutTitleSettings().ShouldBe(["--bg", "--resume", "sess-9"]);
    }

    [Fact]
    public async Task ReportWhenTheResumeStartedACopy()
    {
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(0, "backgrounded · 99aa88bb · repos-31\nnote: the session is already running, so a copy was started", string.Empty));

        Outcome message = await Handler.HandleAsync(new AdoptSession(SessionTestData.Terminal("repos-31", 4242)), CancellationToken.None);

        AdoptSessionOutcome.Failed failed = message.ShouldBeOfType<AdoptSessionOutcome.Failed>();
        failed.Name.ShouldBe(Listed.As("repos-31"));
        failed.Message.ShouldContain("copy");
    }

    [Fact]
    public async Task RefuseWhenTheProcessIdNowBelongsToAnotherProcess()
    {
        FakeProcessRegistry reused = new FakeProcessRegistry().Running(4242, Fixtures.Noon.AddMinutes(10));
        AdoptSessionHandler handler = new(new ClaudeCli(processes, Claude), reused, transcripts);

        Outcome message = await handler.HandleAsync(new AdoptSession(SessionTestData.Terminal("repos-31", 4242)), CancellationToken.None);

        message.ShouldBe(new AdoptSessionOutcome.ProcessGone(Listed.As("repos-31")));
        reused.Terminated.ShouldBeEmpty();
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task RefuseToAdoptASessionThatHasNoMessagesYetBecauseThereIsNothingToResume()
    {
        AdoptSessionHandler handler = new(new ClaudeCli(processes, Claude), processTable, new FakeTranscripts());

        Outcome message = await handler.HandleAsync(new AdoptSession(SessionTestData.Terminal("repos-f6", 4242)), CancellationToken.None);

        message.ShouldBe(new AdoptSessionOutcome.NoMessages(Listed.As("repos-f6")));
        processTable.Terminated.ShouldBeEmpty();
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task CloseTheOldTabAfterAContinuedResume()
    {
        processTable.InTree(1, "WindowsTerminal", 0, Fixtures.Noon.AddHours(-1)).InTree(4000, "pwsh", 1, Fixtures.Noon.AddMinutes(-1)).InTree(4242, "claude", 4000);
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(0, "backgrounded · 81cdb0f9 · repos-31", string.Empty));

        Outcome message = await Handler.HandleAsync(new AdoptSession(SessionTestData.Terminal("repos-31", 4242)), CancellationToken.None);

        processTable.Terminated.ShouldBe([4242]);
        processTable.EndedCleanly.ShouldBe([4000]);
        message.ShouldBe(new AdoptSessionOutcome.Moved(Listed.As("repos-31"), TabClosed: true));
    }

    [Fact]
    public async Task KeepTheOldShellWhenTheResumeFails()
    {
        processTable.InTree(1, "WindowsTerminal", 0, Fixtures.Noon.AddHours(-1)).InTree(4000, "pwsh", 1, Fixtures.Noon.AddMinutes(-1)).InTree(4242, "claude", 4000);
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(1, string.Empty, "source session not found"));

        Outcome message = await Handler.HandleAsync(new AdoptSession(SessionTestData.Terminal("repos-31", 4242)), CancellationToken.None);

        processTable.EndedCleanly.ShouldBeEmpty();
        processTable.Terminated.ShouldBe([4242]);
        message.ShouldBe(new AdoptSessionOutcome.Failed(Listed.As("repos-31"), "source session not found"));
    }

    [Fact]
    public async Task LeaveAnotherTabsShellWhenTheParentIdIsReused()
    {
        // The launching shell exited; its id now belongs to a pwsh that started later, the root of another tab.
        processTable.InTree(1, "WindowsTerminal", 0, Fixtures.Noon.AddHours(-1)).InTree(4000, "pwsh", 1, Fixtures.Noon.AddMinutes(5)).InTree(4242, "claude", 4000);
        processes.Answer(request => request.Arguments.Contains("--resume"), new ProcessResult(0, "backgrounded · 81cdb0f9 · repos-31", string.Empty));

        Outcome message = await Handler.HandleAsync(new AdoptSession(SessionTestData.Terminal("repos-31", 4242)), CancellationToken.None);

        processTable.Terminated.ShouldBe([4242]);
        processTable.EndedCleanly.ShouldBeEmpty();
        message.ShouldBe(new AdoptSessionOutcome.Moved(Listed.As("repos-31"), TabClosed: false));
    }

    [Fact]
    public async Task KeepTheOldShellWhenTheResumeThrows()
    {
        processTable.InTree(1, "WindowsTerminal", 0, Fixtures.Noon.AddHours(-1)).InTree(4000, "pwsh", 1, Fixtures.Noon.AddMinutes(-1)).InTree(4242, "claude", 4000);
        processes.Throw(request => request.Arguments.Contains("--resume"), new ProcessTimedOutException("claude.exe", TimeSpan.FromSeconds(30)));

        await Should.ThrowAsync<ProcessTimedOutException>(() => Handler.HandleAsync(new AdoptSession(SessionTestData.Terminal("repos-31", 4242)), CancellationToken.None));

        processTable.EndedCleanly.ShouldBeEmpty();
    }
}