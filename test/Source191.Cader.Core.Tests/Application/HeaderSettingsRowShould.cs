using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class HeaderSettingsRowShould
{
    private const int OwnProcess = 4100;

    private static readonly ToolVersion Running = new("0.20.0");
    private static readonly ClaudeCodeVersion Claude = new ClaudeCodeVersion.Reported("2.1.310");

    private readonly FakeProcessRegistry processes = new();
    private readonly InMemoryState state = new();
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly ClaudeVersionWatch known = new(Task.FromResult<ClaudeVersionReport>(new ClaudeVersionReport.Printed("2.1.310")));
    private readonly UpdateCheck updates;

    public HeaderSettingsRowShould()
    {
        updates = new UpdateCheck(Running, UpdateChannel.Stable, () => true, state, new FakePackageVersions(["0.20.0"]), new PackagedNotes(Running, new FakePackagedReleaseNotes(), new DiagnosticLog(clock, [])), new Announcements(), clock);
    }

    [Fact]
    public void ShowTheVersionsAndItsMemory()
    {
        processes.Using(OwnProcess, Fixtures.Noon.AddMinutes(-5), MemorySize.FromMegabytes(35));
        HeaderSettingsRow header = new(Running, known, updates, processes, OwnProcess);

        IReadOnlyList<IReadOnlyList<TextPart>> rows = header.Rows(118);

        rows.ShouldHaveSingleItem().ShouldBe(Wording.SettingsRow(Running, Claude, updates.Status, MemorySize.FromMegabytes(35)));
    }

    [Fact]
    public void ShowZeroWhenTheProcessCannotBeMeasured()
    {
        HeaderSettingsRow header = new(Running, known, updates, processes, OwnProcess);

        IReadOnlyList<IReadOnlyList<TextPart>> rows = header.Rows(118);

        rows.ShouldHaveSingleItem().ShouldBe(Wording.SettingsRow(Running, Claude, updates.Status, MemorySize.Zero));
    }

    [Fact]
    public async Task ShowTheUpdateStatusAsItIsNow()
    {
        HeaderSettingsRow header = new(Running, known, updates, processes, OwnProcess);
        IReadOnlyList<TextPart> before = header.Rows(118).Single();
        ReleaseVersion newer = ReleaseVersions.Version("0.21.0");
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-1), new NewestRelease.Found(newer)));

        await updates.RunAsync(TestContext.Current.CancellationToken);
        IReadOnlyList<TextPart> after = header.Rows(118).Single();

        before.ShouldBe(Wording.SettingsRow(Running, Claude, new UpdateStatus.UpToDate(ReleaseVersions.Version("0.9.0")), MemorySize.Zero));
        after.ShouldBe(Wording.SettingsRow(Running, Claude, new UpdateStatus.Available(ReleaseVersions.Version("0.20.0"), newer), MemorySize.Zero));
    }

    [Fact]
    public void ShowTheVersionAsBeingRead()
    {
        TaskCompletionSource<ClaudeVersionReport> read = new();
        HeaderSettingsRow header = new(Running, new ClaudeVersionWatch(read.Task), updates, processes, OwnProcess);

        string row = string.Concat(header.Rows(118).Single().Select(part => part.Text));

        row.ShouldEndWith("Claude reading");
    }

    [Fact]
    public async Task ShowTheVersionOnceKnown()
    {
        TaskCompletionSource<ClaudeVersionReport> read = new();
        ClaudeVersionWatch watch = new(read.Task);
        HeaderSettingsRow header = new(Running, watch, updates, processes, OwnProcess);
        IReadOnlyList<TextPart> before = header.Rows(118).Single();

        read.SetResult(new ClaudeVersionReport.Printed("2.1.330"));
        await watch.WithinAsync(TimeSpan.FromSeconds(5), clock);
        IReadOnlyList<TextPart> after = header.Rows(118).Single();

        before.ShouldBe(Wording.SettingsRow(Running, new ClaudeCodeVersion.BeingRead(), updates.Status, MemorySize.Zero));
        after.ShouldBe(Wording.SettingsRow(Running, new ClaudeCodeVersion.Reported("2.1.330"), updates.Status, MemorySize.Zero));
    }
}