using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application.Views;

/// <summary>What the update key does with what the update check knows: ask with what changed, or say why there is nothing to do.</summary>
public sealed class SelfUpdateShould
{
    private const string Changelog = "## 0.21.0\n### Added\n- A key that opens the Northwind order (#171)\n## 0.20.0\n### Fixed\n- Renaming an order keeps its history (#169)\n## 0.19.0\n### Fixed\n- The supplier column no longer flickers (#150)\n";

    private const string PreviewChangelog = "## Unreleased\n### Added\n- A key that opens the Northwind order (#171)\n- A filter for suppliers (#180)\n## 0.21.1\n### Fixed\n- Renaming an order keeps its history (#169)\n## 0.21.0\n### Fixed\n- The supplier column no longer flickers (#150)\n";

    private const string RunningPreviewChangelog = "## Unreleased\n### Added\n- A key that opens the Northwind order (#171)\n## 0.21.1\n### Fixed\n- Renaming an order keeps its history (#169)\n";

    private static readonly UpdateAnswer JustNow = new UpdateAnswer.Known(TimeSpan.Zero);

    [Fact]
    public void AskWithTheNotesBetweenTheRunningAndNewestVersions()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"));

        UpdateDecision.Ask ask = SelfUpdate.Decide(available, JustNow, inFront: true, Notes(Changelog), ReleaseNotes.None).ShouldBeOfType<UpdateDecision.Ask>();

        ask.Current.ShouldBe(ReleaseVersions.Version("0.19.0"));
        ask.Newest.ShouldBe(ReleaseVersions.Version("0.21.0"));
        ask.Changes.ShouldBeOfType<ReleaseChanges.Listed>().Sections.Select(section => section.Version.ToString()).ShouldBe(["0.21.0", "0.20.0"]);
    }

    [Fact]
    public void SayTheNotesAreUnreadOnlyWhenNoneAreRecorded()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"));

        UpdateDecision.Ask ask = SelfUpdate.Decide(available, JustNow, inFront: true, ReleaseNotes.None, Notes(Changelog)).ShouldBeOfType<UpdateDecision.Ask>();

        ask.Newest.ShouldBe(ReleaseVersions.Version("0.21.0"));
        ask.Changes.ShouldBe(new ReleaseChanges.Unread());
    }

    [Fact]
    public void ListAnEmptyRangeAsRead()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.21.0"), ReleaseVersions.Version("0.21.1"));

        UpdateDecision.Ask ask = SelfUpdate.Decide(available, JustNow, inFront: true, Notes(Changelog), ReleaseNotes.None).ShouldBeOfType<UpdateDecision.Ask>();

        ask.Changes.ShouldBeOfType<ReleaseChanges.Listed>().Sections.ShouldBeEmpty();
    }

    [Fact]
    public void ListThePreviewsNewEntriesBeforeTheStableSections()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.21.0"), ReleaseVersions.Version("0.22.0-preview.73"));

        UpdateDecision.Ask ask = SelfUpdate.Decide(available, JustNow, inFront: true, Notes(PreviewChangelog), Notes(RunningPreviewChangelog)).ShouldBeOfType<UpdateDecision.Ask>();

        IReadOnlyList<ReleaseSection> sections = ask.Changes.ShouldBeOfType<ReleaseChanges.Listed>().Sections;
        sections.Select(section => section.Version.ToString()).ShouldBe(["0.22.0-preview.73", "0.21.1"]);
        sections[0].Entries.ShouldBe([new ReleaseEntry(ChangeKind.Added, "A filter for suppliers (#180)")]);
    }

    [Fact]
    public void ListAPreviewWithoutOwnNotesAsUnchecked()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.22.0-preview.72"), ReleaseVersions.Version("0.22.0-preview.73"));

        UpdateDecision.Ask ask = SelfUpdate.Decide(available, JustNow, inFront: true, Notes(PreviewChangelog), ReleaseNotes.None).ShouldBeOfType<UpdateDecision.Ask>();

        ask.Changes.ShouldBeOfType<ReleaseChanges.ListedWithoutOwnNotes>().Sections.Single().Entries.Count.ShouldBe(2);
    }

    [Fact]
    public void AskWithWhatIsRecordedWhenTheSourceCannotBeReached()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"));

        SelfUpdate.Decide(available, new UpdateAnswer.Unreachable(), inFront: true, Notes(Changelog), ReleaseNotes.None).ShouldBeOfType<UpdateDecision.Ask>();
    }

    [Fact]
    public void OnlySayAReleaseIsAvailableBehindADialogOrAnotherTab()
    {
        UpdateStatus available = new UpdateStatus.Available(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"));

        SelfUpdate.Decide(available, JustNow, inFront: false, Notes(Changelog), ReleaseNotes.None).ShouldBe(new UpdateDecision.Announce(ReleaseVersions.Version("0.21.0")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SayThisIsTheNewestAndWhenItWasAsked(bool inFront)
    {
        SelfUpdate.Decide(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.21.0")), new UpdateAnswer.Known(TimeSpan.FromMinutes(3)), inFront, ReleaseNotes.None, ReleaseNotes.None)
            .ShouldBe(new UpdateDecision.Refuse(new StatusMessage.UpToDate(ReleaseVersions.Version("0.21.0"), TimeSpan.FromMinutes(3))));
    }

    [Fact]
    public void NotSayThisIsTheNewestWhenTheSourceCannotBeReached()
    {
        SelfUpdate.Decide(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.21.0")), new UpdateAnswer.Unreachable(), inFront: true, ReleaseNotes.None, ReleaseNotes.None)
            .ShouldBe(new UpdateDecision.Refuse(new StatusMessage.ReleasesNotReached()));
    }

    [Fact]
    public void SayTheCheckIsOff()
    {
        SelfUpdate.Decide(new UpdateStatus.Off(), new UpdateAnswer.Unreachable(), inFront: true, ReleaseNotes.None, ReleaseNotes.None).ShouldBe(new UpdateDecision.Refuse(new StatusMessage.UpdateCheckOff()));
    }

    [Fact]
    public void SendALocalBuildBackToInstallLocal()
    {
        SelfUpdate.Decide(new UpdateStatus.LocalBuild(), JustNow, inFront: true, ReleaseNotes.None, ReleaseNotes.None).ShouldBe(new UpdateDecision.Refuse(new StatusMessage.LocalBuild()));
    }

    [Fact]
    public void AskOnlyForACopyThatFollowsReleases()
    {
        SelfUpdate.Asks(new UpdateStatus.Available(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"))).ShouldBeTrue();
        SelfUpdate.Asks(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.21.0"))).ShouldBeTrue();
        SelfUpdate.Asks(new UpdateStatus.Off()).ShouldBeFalse();
        SelfUpdate.Asks(new UpdateStatus.LocalBuild()).ShouldBeFalse();
    }

    private static ReleaseNotes Notes(string text)
    {
        ReleaseNotes.TryParse(text, out ReleaseNotes? notes).ShouldBeTrue();

        return notes;
    }
}