using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application.Views;

/// <summary>What the update key does with what the update check knows: ask with what changed, or say why there is nothing to do.</summary>
public sealed class SelfUpdateShould
{
    private const string Changelog = "## 0.21.0\n### Added\n- A key that opens the Northwind order (#171)\n## 0.20.0\n### Fixed\n- Renaming an order keeps its history (#169)\n## 0.19.0\n### Fixed\n- The supplier column no longer flickers (#150)\n";

    private const string PreviewChangelog = "## Unreleased\n### Added\n- A key that opens the Northwind order (#171)\n- A filter for suppliers (#180)\n## 0.21.1\n### Fixed\n- Renaming an order keeps its history (#169)\n## 0.21.0\n### Fixed\n- The supplier column no longer flickers (#150)\n";

    private const string RunningPreviewChangelog = "## Unreleased\n### Added\n- A key that opens the Northwind order (#171)\n## 0.21.1\n### Fixed\n- Renaming an order keeps its history (#169)\n";

    [Fact]
    public void AskWithTheNotesBetweenTheRunningAndNewestVersions()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"));

        UpdateDecision.Ask ask = SelfUpdate.Decide(available, Notes(Changelog), ReleaseNotes.None).ShouldBeOfType<UpdateDecision.Ask>();

        ask.Current.ShouldBe(ReleaseVersions.Version("0.19.0"));
        ask.Newest.ShouldBe(ReleaseVersions.Version("0.21.0"));
        ask.Changes.ShouldBeOfType<ReleaseChanges.Listed>().Sections.Select(section => section.Version.ToString()).ShouldBe(["0.21.0", "0.20.0"]);
    }

    [Fact]
    public void SayTheNotesAreUnreadOnlyWhenNoneAreRecorded()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"));

        UpdateDecision.Ask ask = SelfUpdate.Decide(available, ReleaseNotes.None, Notes(Changelog)).ShouldBeOfType<UpdateDecision.Ask>();

        ask.Newest.ShouldBe(ReleaseVersions.Version("0.21.0"));
        ask.Changes.ShouldBe(new ReleaseChanges.Unread());
    }

    [Fact]
    public void ListAnEmptyRangeAsRead()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.21.0"), ReleaseVersions.Version("0.21.1"));

        UpdateDecision.Ask ask = SelfUpdate.Decide(available, Notes(Changelog), ReleaseNotes.None).ShouldBeOfType<UpdateDecision.Ask>();

        ask.Changes.ShouldBeOfType<ReleaseChanges.Listed>().Sections.ShouldBeEmpty();
    }

    [Fact]
    public void ListThePreviewsNewEntriesBeforeTheStableSections()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.21.0"), ReleaseVersions.Version("0.22.0-preview.73"));

        UpdateDecision.Ask ask = SelfUpdate.Decide(available, Notes(PreviewChangelog), Notes(RunningPreviewChangelog)).ShouldBeOfType<UpdateDecision.Ask>();

        IReadOnlyList<ReleaseSection> sections = ask.Changes.ShouldBeOfType<ReleaseChanges.Listed>().Sections;
        sections.Select(section => section.Version.ToString()).ShouldBe(["0.22.0-preview.73", "0.21.1"]);
        sections[0].Entries.ShouldBe([new ReleaseEntry(ChangeKind.Added, "A filter for suppliers (#180)")]);
    }

    [Fact]
    public void ListAPreviewWithoutOwnNotesAsUnchecked()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.22.0-preview.72"), ReleaseVersions.Version("0.22.0-preview.73"));

        UpdateDecision.Ask ask = SelfUpdate.Decide(available, Notes(PreviewChangelog), ReleaseNotes.None).ShouldBeOfType<UpdateDecision.Ask>();

        ask.Changes.ShouldBeOfType<ReleaseChanges.ListedWithoutOwnNotes>().Sections.Single().Entries.Count.ShouldBe(2);
    }

    [Fact]
    public void SayUpToDateOtherwise()
    {
        SelfUpdate.Decide(new UpdateStatus.UpToDate(), ReleaseNotes.None, ReleaseNotes.None).ShouldBe(new UpdateDecision.Refuse(new StatusMessage.UpToDate()));
    }

    [Fact]
    public void SayTheCheckIsOff()
    {
        SelfUpdate.Decide(new UpdateStatus.Off(), ReleaseNotes.None, ReleaseNotes.None).ShouldBe(new UpdateDecision.Refuse(new StatusMessage.UpdateCheckOff()));
    }

    [Fact]
    public void SendALocalBuildBackToInstallLocal()
    {
        SelfUpdate.Decide(new UpdateStatus.LocalBuild(), ReleaseNotes.None, ReleaseNotes.None).ShouldBe(new UpdateDecision.Refuse(new StatusMessage.LocalBuild()));
    }

    private static ReleaseNotes Notes(string text)
    {
        ReleaseNotes.TryParse(text, out ReleaseNotes? notes).ShouldBeTrue();

        return notes;
    }
}
