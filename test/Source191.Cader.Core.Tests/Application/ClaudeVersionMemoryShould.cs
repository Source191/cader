using Source191.Cader.Adapters.Claude;
using Source191.Cader.Application;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class ClaudeVersionMemoryShould
{
    private const string Claude = @"C:\Users\me\.local\bin\claude.exe";

    private static readonly FileStamp Installed = new(241_172_480, Fixtures.Noon.AddDays(-3));
    private static readonly FileStamp Updated = new(241_180_672, Fixtures.Noon.AddHours(-1));

    private readonly InMemoryState state = new();
    private readonly FakeFolders folders = new();
    private readonly TaskCompletionSource answered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly FakeProcessRunner processes = new FakeProcessRunner()
        .Answer(request => request.Arguments.Contains("--version"), new ProcessResult(0, "2.1.331 (Claude Code)\n", string.Empty));

    private ClaudeVersionMemory Memory => new(state, folders, new ClaudeCli(processes, Claude), Claude);

    private int VersionRuns => processes.CapturedRequests.Count(request => request.Arguments.Contains("--version"));

    [Fact]
    public async Task AnswerTheRememberedVersionForAnUnchangedExecutable()
    {
        folders.WithStamp(Claude, Installed);
        await state.WriteClaudeVersionAsync(new ClaudeVersionRecord.Remembered(Installed, "2.1.330"));

        ClaudeVersionWatch watch = await Memory.RecallAsync(TestContext.Current.CancellationToken);

        watch.Current.ShouldBe(new ClaudeCodeVersion.Reported("2.1.330"));
        VersionRuns.ShouldBe(0);
    }

    [Fact]
    public async Task AnswerBeingReadForAChangedOne()
    {
        folders.WithStamp(Claude, Updated);
        await state.WriteClaudeVersionAsync(new ClaudeVersionRecord.Remembered(Installed, "2.1.330"));
        processes.WhileRunning = _ => answered.Task;

        ClaudeVersionWatch watch = await Memory.RecallAsync(TestContext.Current.CancellationToken);
        ClaudeCodeVersion beforeTheAnswer = watch.Current;
        answered.SetResult();
        await watch.WithinAsync(TimeSpan.FromSeconds(5), TimeProvider.System);

        beforeTheAnswer.ShouldBe(new ClaudeCodeVersion.BeingRead());
        watch.Current.ShouldBe(new ClaudeCodeVersion.Reported("2.1.331"));
        VersionRuns.ShouldBe(1);
    }

    [Fact]
    public async Task RememberAVersionOnceRead()
    {
        folders.WithStamp(Claude, Updated);

        ClaudeVersionWatch watch = await Memory.RecallAsync(TestContext.Current.CancellationToken);
        await watch.WithinAsync(TimeSpan.FromSeconds(5), TimeProvider.System);

        (await state.ReadClaudeVersionAsync()).ShouldBe(new ClaudeVersionRecord.Remembered(Updated, "2.1.331"));
    }

    [Fact]
    public async Task RememberNoVersionThatWasNotRead()
    {
        folders.WithStamp(Claude, Updated);
        processes.Fail(new InvalidOperationException("claude could not be started"));

        ClaudeVersionWatch watch = await Memory.RecallAsync(TestContext.Current.CancellationToken);
        await watch.WithinAsync(TimeSpan.FromSeconds(5), TimeProvider.System);

        watch.Current.ShouldBe(new ClaudeCodeVersion.Unknown());
        (await state.ReadClaudeVersionAsync()).ShouldBe(new ClaudeVersionRecord.None());
    }

    [Fact]
    public async Task ReadTheVersionEveryTimeWhenTheExecutableCannotBeStamped()
    {
        await state.WriteClaudeVersionAsync(new ClaudeVersionRecord.Remembered(Installed, "2.1.330"));

        ClaudeVersionWatch watch = await Memory.RecallAsync(TestContext.Current.CancellationToken);
        await watch.WithinAsync(TimeSpan.FromSeconds(5), TimeProvider.System);

        watch.Current.ShouldBe(new ClaudeCodeVersion.Reported("2.1.331"));
        (await state.ReadClaudeVersionAsync()).ShouldBe(new ClaudeVersionRecord.Remembered(Installed, "2.1.330"));
    }

    [Fact]
    public async Task ShowAVersionThatCannotBeRemembered()
    {
        folders.WithStamp(Claude, Updated);
        state.FailNextClaudeVersionWrite(new IOException("The disc is full."));

        ClaudeVersionWatch watch = await Memory.RecallAsync(TestContext.Current.CancellationToken);
        await watch.WithinAsync(TimeSpan.FromSeconds(5), TimeProvider.System);

        watch.Current.ShouldBe(new ClaudeCodeVersion.Reported("2.1.331"));
    }
}
