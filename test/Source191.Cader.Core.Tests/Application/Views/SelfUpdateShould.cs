using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application.Views;

/// <summary>What the update key does with what the update check knows: offer the update with what changed, or answer on the status line.</summary>
public sealed class SelfUpdateShould
{
    private const string Changelog = "## 0.21.0\n### Added\n- A key that opens the Northwind order (#171)\n## 0.20.0\n### Fixed\n- Renaming an order keeps its history (#169)\n## 0.19.0\n### Fixed\n- The supplier column no longer flickers (#150)\n";

    private const string PreviewChangelog = "## Unreleased\n### Added\n- A key that opens the Northwind order (#171)\n- A filter for suppliers (#180)\n## 0.21.1\n### Fixed\n- Renaming an order keeps its history (#169)\n## 0.21.0\n### Fixed\n- The supplier column no longer flickers (#150)\n";

    private const string RunningPreviewChangelog = "## Unreleased\n### Added\n- A key that opens the Northwind order (#171)\n## 0.21.1\n### Fixed\n- Renaming an order keeps its history (#169)\n";

    private static readonly UpdateStatus.Available TwoBehind = new(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"));

    [Fact]
    public void OfferTheNotesBetweenTheRunningAndNewestVersions()
    {
        UpdateOffer offer = SelfUpdate.Offer(TwoBehind, InstallKind.Script, Notes(Changelog), ReleaseNotes.None);

        offer.Current.ShouldBe(ReleaseVersions.Version("0.19.0"));
        offer.Newest.ShouldBe(ReleaseVersions.Version("0.21.0"));
        offer.Changes.ShouldBeOfType<ReleaseChanges.Listed>().Sections.Select(section => section.Version.ToString()).ShouldBe(["0.21.0", "0.20.0"]);
    }

    [Theory]
    [InlineData(InstallKind.Winget, UpdateRoute.InTab)]
    [InlineData(InstallKind.Script, UpdateRoute.InTab)]
    [InlineData(InstallKind.ByHand, UpdateRoute.ReleasePage)]
    [InlineData(InstallKind.LocalBuild, UpdateRoute.ReleasePage)]
    public void UpdateInATabOnlyForAnInstallThatUpdatesItself(InstallKind kind, UpdateRoute route)
    {
        SelfUpdate.Offer(TwoBehind, kind, Notes(Changelog), ReleaseNotes.None).Route.ShouldBe(route);
    }

    [Fact]
    public void SayTheNotesAreUnreadOnlyWhenNoneAreRecorded()
    {
        UpdateOffer offer = SelfUpdate.Offer(TwoBehind, InstallKind.Script, ReleaseNotes.None, Notes(Changelog));

        offer.Newest.ShouldBe(ReleaseVersions.Version("0.21.0"));
        offer.Changes.ShouldBe(new ReleaseChanges.Unread());
    }

    [Fact]
    public void ListAnEmptyRangeAsRead()
    {
        UpdateStatus.Available available = new(ReleaseVersions.Version("0.21.0"), ReleaseVersions.Version("0.21.1"));

        SelfUpdate.Offer(available, InstallKind.Script, Notes(Changelog), ReleaseNotes.None).Changes.ShouldBeOfType<ReleaseChanges.Listed>().Sections.ShouldBeEmpty();
    }

    [Fact]
    public void ListThePreviewsNewEntriesBeforeTheStableSections()
    {
        UpdateStatus.Available available = new(ReleaseVersions.Version("0.21.0"), ReleaseVersions.Version("0.22.0-preview.73"));

        UpdateOffer offer = SelfUpdate.Offer(available, InstallKind.Script, Notes(PreviewChangelog), Notes(RunningPreviewChangelog));

        IReadOnlyList<ReleaseSection> sections = offer.Changes.ShouldBeOfType<ReleaseChanges.Listed>().Sections;
        sections.Select(section => section.Version.ToString()).ShouldBe(["0.22.0-preview.73", "0.21.1"]);
        sections[0].Entries.ShouldBe([new ReleaseEntry(ChangeKind.Added, "A filter for suppliers (#180)")]);
    }

    [Fact]
    public void ListAPreviewWithoutOwnNotesAsUnchecked()
    {
        UpdateStatus.Available available = new(ReleaseVersions.Version("0.22.0-preview.72"), ReleaseVersions.Version("0.22.0-preview.73"));

        SelfUpdate.Offer(available, InstallKind.Script, Notes(PreviewChangelog), ReleaseNotes.None).Changes.ShouldBeOfType<ReleaseChanges.ListedWithoutOwnNotes>().Sections.Single().Entries.Count.ShouldBe(2);
    }

    [Fact]
    public void AnswerAReleaseFoundByAskingOnTheStatusLine()
    {
        SelfUpdate.Answer(TwoBehind, new UpdateAnswer.Known(TimeSpan.Zero)).ShouldBe(new StatusMessage.NewerReleaseFound(ReleaseVersions.Version("0.21.0")));
    }

    [Fact]
    public void AnswerARecordedReleaseWhenTheSourceCannotBeReached()
    {
        SelfUpdate.Answer(TwoBehind, new UpdateAnswer.Unreachable()).ShouldBe(new StatusMessage.NewerReleaseFound(ReleaseVersions.Version("0.21.0")));
    }

    [Fact]
    public void SayThisIsTheNewestAndWhenItWasAsked()
    {
        SelfUpdate.Answer(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.21.0")), new UpdateAnswer.Known(TimeSpan.FromMinutes(3)))
            .ShouldBe(new StatusMessage.UpToDate(ReleaseVersions.Version("0.21.0"), TimeSpan.FromMinutes(3)));
    }

    [Fact]
    public void NotSayThisIsTheNewestWhenTheSourceCannotBeReached()
    {
        SelfUpdate.Answer(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.21.0")), new UpdateAnswer.Unreachable()).ShouldBe(new StatusMessage.ReleasesNotReached());
    }

    [Fact]
    public void SayTheCheckIsOff()
    {
        SelfUpdate.Answer(new UpdateStatus.Off(), new UpdateAnswer.Unreachable()).ShouldBe(new StatusMessage.UpdateCheckOff());
    }

    [Fact]
    public void SendALocalBuildBackToInstallLocal()
    {
        SelfUpdate.Answer(new UpdateStatus.LocalBuild(), new UpdateAnswer.Unreachable()).ShouldBe(new StatusMessage.LocalBuild());
    }

    [Fact]
    public void AskOnlyForACopyThatFollowsReleases()
    {
        SelfUpdate.Asks(TwoBehind).ShouldBeTrue();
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
