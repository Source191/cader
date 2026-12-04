using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class PackagedNotesShould
{
    private const string Changelog = "## 0.21.0\n### Added\n- A key that opens the Northwind order (#171)\n";

    private readonly DiagnosticLog log = new(new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero)), []);

    [Fact]
    public void HoldNoNotesBeforeTheyAreRead()
    {
        PackagedNotes notes = new(new ToolVersion("0.21.0"), new FakePackagedReleaseNotes(Changelog), log);

        notes.Current.ShouldBe(ReleaseNotes.None);
    }

    [Fact]
    public async Task HoldTheNotesOnceRead()
    {
        PackagedNotes notes = new(new ToolVersion("0.21.0"), new FakePackagedReleaseNotes(Changelog), log);

        ReleaseNotes read = await notes.LoadAsync();

        read.Sections.Single().Version.ShouldBe(ReleaseVersions.Version("0.21.0"));
        notes.Current.ShouldBe(read);
    }

    [Fact]
    public async Task ReadTheFileOnlyOnce()
    {
        FakePackagedReleaseNotes packaged = new(Changelog);
        PackagedNotes notes = new(new ToolVersion("0.21.0"), packaged, log);

        await notes.LoadAsync();
        await notes.LoadAsync();

        packaged.Reads.ShouldBe(1);
    }

    [Fact]
    public async Task HoldNoNotesAndLogItOnceWhenTheFileCannotBeRead()
    {
        PackagedNotes notes = new(new ToolVersion("0.21.0"), new FakePackagedReleaseNotes(), log);

        (await notes.LoadAsync()).ShouldBe(ReleaseNotes.None);
        await notes.LoadAsync();

        notes.Current.ShouldBe(ReleaseNotes.None);
        log.Snapshot().Select(timed => timed.Event).ShouldBe([new PackagedNotesUnreadable(new ToolVersion("0.21.0"))]);
    }

    [Fact]
    public async Task HoldNoNotesWhenTheFileHoldsNone()
    {
        PackagedNotes notes = new(new ToolVersion("0.21.0"), new FakePackagedReleaseNotes("Release notes: https://github.com/Source191/cader/releases"), log);

        (await notes.LoadAsync()).ShouldBe(ReleaseNotes.None);
    }
}
