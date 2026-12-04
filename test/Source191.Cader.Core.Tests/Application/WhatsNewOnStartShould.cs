using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class WhatsNewOnStartShould
{
    private const string Changelog = "## Unreleased\n### Added\n- Not yet (#175)\n## 0.21.0\n### Added\n- A key that opens the Northwind order (#171)\n## 0.20.0\n### Fixed\n- Renaming an order keeps its history (#169)\n## 0.19.0\n### Fixed\n- The supplier column no longer flickers (#150)\n";

    private readonly InMemoryState state = new();
    private readonly DiagnosticLog log = new(new FakeTimeProvider(new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero)), []);

    [Fact]
    public async Task SayItWasUpdatedSinceTheVersionThatLastRanAndRecordTheRunningOne()
    {
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.19.0"));

        StatusMessage said = await OnStart("0.21.0", new FakePackagedReleaseNotes(Changelog)).DecideAsync();

        said.ShouldBe(new StatusMessage.UpdatedTo(ReleaseVersions.Version("0.21.0")));
        (await state.ReadLastRunAsync()).ShouldBe(new LastRun.Ran(ReleaseVersions.Version("0.21.0")));
    }

    [Fact]
    public async Task ShowNothingWhenTheSameVersionRanLast()
    {
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.21.0"));
        FakePackagedReleaseNotes packaged = new(Changelog);

        (await OnStart("0.21.0", packaged).DecideAsync()).ShouldBe(StatusMessage.None);
        packaged.Reads.ShouldBe(0);
    }

    [Fact]
    public async Task WriteNothingWhenTheSameVersionRanLast()
    {
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.21.0"));
        int written = state.LastRunWrites;

        await OnStart("0.21.0", new FakePackagedReleaseNotes(Changelog)).DecideAsync();

        state.LastRunWrites.ShouldBe(written);
    }

    [Fact]
    public async Task ShowNothingOnAFirstEverStartAndRecordTheVersion()
    {
        FakePackagedReleaseNotes packaged = new(Changelog);

        (await OnStart("0.21.0", packaged).DecideAsync()).ShouldBe(StatusMessage.None);

        (await state.ReadLastRunAsync()).ShouldBe(new LastRun.Ran(ReleaseVersions.Version("0.21.0")));
        packaged.Reads.ShouldBe(0);
    }

    [Theory]
    [InlineData("0.21.0-local")]
    [InlineData("0.21.0-preview.3")]
    [InlineData("")]
    public async Task ShowAndRecordNothingForADevelopmentBuild(string running)
    {
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.19.0"));

        (await OnStart(running, new FakePackagedReleaseNotes(Changelog)).DecideAsync()).ShouldBe(StatusMessage.None);

        (await state.ReadLastRunAsync()).ShouldBe(new LastRun.Ran(ReleaseVersions.Version("0.19.0")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShowNothingAndLogItWhenThePackagedNotesCannotBeRead(bool fileMissing)
    {
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.19.0"));
        FakePackagedReleaseNotes packaged = fileMissing
            ? new FakePackagedReleaseNotes(new PackageNotes.NothingLearned())
            : new FakePackagedReleaseNotes("Release notes: https://github.com/Source191/cader/releases/tag/v0.21.0");

        (await OnStart("0.21.0", packaged).DecideAsync()).ShouldBe(StatusMessage.None);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new PackagedNotesUnreadable(new ToolVersion("0.21.0"))]);
        (await state.ReadLastRunAsync()).ShouldBe(new LastRun.Ran(ReleaseVersions.Version("0.21.0")));
    }

    [Fact]
    public async Task ShowNothingAfterGoingBackToAnOlderVersionAndRecordIt()
    {
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.21.0"));

        (await OnStart("0.20.0", new FakePackagedReleaseNotes(Changelog)).DecideAsync()).ShouldBe(StatusMessage.None);

        (await state.ReadLastRunAsync()).ShouldBe(new LastRun.Ran(ReleaseVersions.Version("0.20.0")));
    }

    [Fact]
    public async Task ShowNothingWhenTheNotesHaveNoSectionInRange()
    {
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.21.0"));

        (await OnStart("0.22.0", new FakePackagedReleaseNotes(Changelog)).DecideAsync()).ShouldBe(StatusMessage.None);
    }

    private WhatsNewOnStart OnStart(string running, FakePackagedReleaseNotes packaged) => new(new ToolVersion(running), state, new PackagedNotes(new ToolVersion(running), packaged, log));
}