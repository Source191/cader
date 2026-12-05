using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application;

public sealed class WordingOfReleaseNotesShould
{
    private const string Changelog = "## 0.21.0\n### Fixed\n- Renaming an order keeps its history (#169)\n### Added\n- A key that opens the Northwind order (#171)\n### Internal\n- The order files are split (#170)\n## 0.20.0\n### Changed\n- The order list is sorted by date (#160)\n## 0.19.5\n### Internal\n- Only internal work (#155)\n";

    [Fact]
    public void TitleTheDialogBeforeAnUpdateFromTheRunningToTheNewestVersion()
    {
        Wording.WhatsNewBeforeUpdateTitle(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0")).ShouldBe("Update Cader 0.19.0 to 0.21.0");
    }

    [Fact]
    public void TitleTheDialogAfterAnUpdateWithTheRunningVersion()
    {
        Wording.WhatsNewAfterUpdateTitle(ReleaseVersions.Version("0.21.0")).ShouldBe("What's new in 0.21.0");
    }

    [Fact]
    public void NameTheButtons()
    {
        Wording.UpdateNowButton.ShouldBe("Update now");
        Wording.LaterButton.ShouldBe("Later");
        Wording.CloseButton.ShouldBe("Close");
    }

    [Fact]
    public void ListEachReleaseUnderItsVersionWithEntriesUnderTheirHeadings()
    {
        Wording.WhatsNewIn(Notes(), ReleaseVersions.Version("0.21.0")).ShouldBe(
        [
            "0.21.0",
            "  Added",
            "    • A key that opens the Northwind order (#171)",
            "  Fixed",
            "    • Renaming an order keeps its history (#169)",
            string.Empty,
            "0.20.0",
            "  Changed",
            "    • The order list is sorted by date (#160)",
            string.Empty,
            "0.19.5",
            "  Internal improvements only: tests, build and code quality; Cader works as before.",
        ]);
    }

    [Fact]
    public void SayWhatUpdateNowDoesBeforeAnUpdate()
    {
        IReadOnlyList<ReleaseSection> sections = Sections(ReleaseVersions.Version("0.20.0"), ReleaseVersions.Version("0.21.0"));

        IReadOnlyList<string> lines = Wording.WhatsNewBeforeUpdate(Offer(new ReleaseChanges.Listed(sections)));

        lines[0].ShouldBe("0.21.0");
        lines[^1].ShouldBe("Update now quits the console and updates it in a new tab; background sessions keep running.");
    }

    [Fact]
    public void LeaveABlankLineBeforeWhatUpdateNowDoes()
    {
        IReadOnlyList<string> lines = Wording.WhatsNewBeforeUpdate(Offer(new ReleaseChanges.Listed(Sections(ReleaseVersions.Version("0.20.0"), ReleaseVersions.Version("0.21.0")))));

        lines[^2].ShouldBe(string.Empty);
    }

    [Fact]
    public void NameEveryHeadingAChangeCanSitUnder()
    {
        ReleaseSection section = new(ReleaseVersions.Version("0.21.0"), [.. Enum.GetValues<ChangeKind>().Select(kind => new ReleaseEntry(kind, $"A {kind} entry (#1)"))]);

        Wording.WhatsNewBeforeUpdate(Offer(new ReleaseChanges.Listed([section]))).SkipLast(2).ShouldBe(
        [
            "0.21.0",
            "  Added",
            "    • A Added entry (#1)",
            "  Changed",
            "    • A Changed entry (#1)",
            "  Fixed",
            "    • A Fixed entry (#1)",
            "  Removed",
            "    • A Removed entry (#1)",
            "  Security",
            "    • A Security entry (#1)",
            "  Internal",
            "    • A Internal entry (#1)",
        ]);
    }

    [Fact]
    public void SayTheNotesCouldNotBeRead()
    {
        Wording.WhatsNewBeforeUpdate(Offer(new ReleaseChanges.Unread())).Take(2).ShouldBe(["The notes for this release could not be read; they are on GitHub at", "https://github.com/Source191/cader/releases/tag/v0.21.0"]);
    }

    [Fact]
    public void HeadAPreviewSectionWithItsVersionAndPreview()
    {
        ReleaseSection preview = new(ReleaseVersions.Version("0.22.0-preview.73"), [new ReleaseEntry(ChangeKind.Added, "A filter for suppliers (#180)")]);
        ReleaseSection stable = new(ReleaseVersions.Version("0.21.1"), [new ReleaseEntry(ChangeKind.Fixed, "Renaming an order keeps its history (#169)")]);

        Wording.WhatsNewBeforeUpdate(Offer(new ReleaseChanges.Listed([preview, stable]))).ShouldBe(
        [
            "0.22.0-preview.73 (preview)",
            "  Added",
            "    • A filter for suppliers (#180)",
            string.Empty,
            "0.21.1",
            "  Fixed",
            "    • Renaming an order keeps its history (#169)",
            string.Empty,
            "Update now quits the console and updates it in a new tab; background sessions keep running.",
        ]);
    }

    [Fact]
    public void SayAPreviewWithNothingNewHasNoChangesYouWouldNotice()
    {
        ReleaseSection preview = new(ReleaseVersions.Version("0.22.0-preview.73"), []);

        Wording.WhatsNewBeforeUpdate(Offer(new ReleaseChanges.Listed([preview]))).Take(2).ShouldBe(["0.22.0-preview.73 (preview)", "  Internal improvements only: tests, build and code quality; Cader works as before."]);
    }

    [Fact]
    public void SayNothingNoticeableForAnEmptyRange()
    {
        Wording.WhatsNewBeforeUpdate(Offer(new ReleaseChanges.Listed([])))[0].ShouldBe("The notes name no changes you would notice in this update.");
    }

    [Fact]
    public void SayTheOwnNotesWereNotRead()
    {
        ReleaseSection preview = new(ReleaseVersions.Version("0.22.0-preview.73"), [new ReleaseEntry(ChangeKind.Added, "A filter for suppliers (#180)")]);

        Wording.WhatsNewBeforeUpdate(Offer(new ReleaseChanges.ListedWithoutOwnNotes([preview]))).Take(4).ShouldBe(
        [
            "This copy's own notes could not be read, so some of these changes may already be in it.",
            string.Empty,
            "0.22.0-preview.73 (preview)",
            "  Added",
        ]);
    }

    [Fact]
    public void EndAnEntryLineWithItsPullRequestNumber()
    {
        IReadOnlyList<string> lines = Wording.WhatsNewIn(Notes(), ReleaseVersions.Version("0.21.0"));

        lines.Where(line => line.TrimStart().StartsWith('•')).ShouldAllBe(line => line.EndsWith(')') && line.Contains("(#", StringComparison.Ordinal));
    }

    [Fact]
    public void SayUpdateNowOpensTheReleasePageForACopyThatCannotUpdateItself()
    {
        UpdateOffer offer = new(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"), new ReleaseChanges.Listed(Sections(ReleaseVersions.Version("0.20.0"), ReleaseVersions.Version("0.21.0"))), UpdateRoute.ReleasePage);

        Wording.WhatsNewBeforeUpdate(offer)[^1].ShouldBe("This copy cannot update itself: Update now opens the release page on GitHub to download it.");
    }

    [Fact]
    public void ListEveryReleaseUpToTheRunningOneWithoutInternalEntries()
    {
        IReadOnlyList<string> lines = Wording.WhatsNewIn(Notes(), ReleaseVersions.Version("0.20.0"));

        lines.ShouldBe(["0.20.0", "  Changed", "    • The order list is sorted by date (#160)", string.Empty, "0.19.5", "  Internal improvements only: tests, build and code quality; Cader works as before."]);
    }

    [Fact]
    public void LeadAPreviewsNotesWithItsOwnUnreleasedEntries()
    {
        ReleaseNotes.TryParse("## Unreleased\n### Added\n- A filter for suppliers (#180)\n### Internal\n- The supplier files are split (#181)\n" + Changelog, out ReleaseNotes? notes).ShouldBeTrue();

        Wording.WhatsNewIn(notes, ReleaseVersions.Version("0.22.0-preview.2")).Take(4).ShouldBe(["0.22.0-preview.2 (preview)", "  Added", "    • A filter for suppliers (#180)", string.Empty]);
    }

    private static UpdateOffer Offer(ReleaseChanges changes) => new(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"), changes, UpdateRoute.InTab);

    private static ReleaseNotes Notes()
    {
        ReleaseNotes.TryParse(Changelog, out ReleaseNotes? notes).ShouldBeTrue();

        return notes;
    }

    private static IReadOnlyList<ReleaseSection> Sections(ReleaseVersion after, ReleaseVersion upTo)
    {
        ReleaseNotes.TryParse(Changelog, out ReleaseNotes? notes).ShouldBeTrue();

        return notes.Between(after, upTo);
    }
}