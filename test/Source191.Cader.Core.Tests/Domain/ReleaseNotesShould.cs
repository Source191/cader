using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class ReleaseNotesShould
{
    private const string Changelog = """
        # Changelog

        Written for the people who use Northwind Tools.

        ## Unreleased

        ### Added

        - A key that is not released yet (#175)

        ## 0.21.0 - 2026-11-20

        ### Added

        - A key that opens the Northwind order in the browser (#171)

        ### Fixed

        - Renaming an order keeps its history (#169)

        ### Internal

        - The order files are split one type per file (#170)

        ## 0.21.0-preview.2

        ### Added

        - A preview of the order key (#168)

        ## 0.20.0

        ### Changed

        - The order list is sorted by date (#160)

        ## 0.19.0

        ### Fixed

        - The supplier column no longer flickers (#150)
        """;

    [Fact]
    public void ReadTheSectionsOfAChangelog()
    {
        ReleaseNotes.TryParse(Changelog, out ReleaseNotes? notes).ShouldBeTrue();

        notes.Sections.Select(section => section.Version.ToString()).ShouldBe(["0.21.0", "0.21.0-preview.2", "0.20.0", "0.19.0"]);
        notes.Sections[0].Entries.ShouldBe(
        [
            new ReleaseEntry(ChangeKind.Added, "A key that opens the Northwind order in the browser (#171)"),
            new ReleaseEntry(ChangeKind.Fixed, "Renaming an order keeps its history (#169)"),
            new ReleaseEntry(ChangeKind.Internal, "The order files are split one type per file (#170)"),
        ]);
        notes.Sections[2].Entries.ShouldBe([new ReleaseEntry(ChangeKind.Changed, "The order list is sorted by date (#160)")]);
        notes.Text.ShouldBe(Changelog);
    }

    [Fact]
    public void ReadAChangelogWithWindowsLineEndings()
    {
        ReleaseNotes.TryParse(Changelog.ReplaceLineEndings("\r\n"), out ReleaseNotes? notes).ShouldBeTrue();

        notes.Sections[0].Entries[1].ShouldBe(new ReleaseEntry(ChangeKind.Fixed, "Renaming an order keeps its history (#169)"));
    }

    [Theory]
    [InlineData("Release notes: https://github.com/Source191/cader/releases/tag/v0.16.1")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("## Unreleased\n\n### Added\n\nNo entries yet.")]
    public void AnswerFalseForTextWithNoVersionSection(string? text)
    {
        ReleaseNotes.TryParse(text, out _).ShouldBeFalse();
    }

    [Fact]
    public void ReadTheUnreleasedEntries()
    {
        string text = string.Join('\n',
            "## Unreleased",
            "Some prose about what is coming.",
            "### Added",
            "- A key that is not released yet (#175)",
            "- The title \u001b]2;owned\u0007stays put (#176)",
            "### Thanks",
            "- Under a heading of an unknown kind (#2)",
            "### Internal",
            "- The order files are split again (#177)",
            "### Fixed",
            "- The supplier column keeps its width (#178)",
            "## 0.21.0",
            "### Added",
            "- A key that opens the Northwind order (#171)");

        ReleaseNotes notes = Parsed(text);

        notes.Unreleased.ShouldBe(
        [
            new ReleaseEntry(ChangeKind.Added, "A key that is not released yet (#175)"),
            new ReleaseEntry(ChangeKind.Added, "The title ]2;ownedstays put (#176)"),
            new ReleaseEntry(ChangeKind.Internal, "The order files are split again (#177)"),
            new ReleaseEntry(ChangeKind.Fixed, "The supplier column keeps its width (#178)"),
        ]);
        notes.Sections.Single().Entries.ShouldBe([new ReleaseEntry(ChangeKind.Added, "A key that opens the Northwind order (#171)")]);
    }

    [Fact]
    public void ReadAChangelogWithOnlyUnreleasedEntries()
    {
        ReleaseNotes notes = Parsed("## Unreleased\n\n### Added\n\n- A key that is not released yet (#175)");

        notes.Sections.ShouldBeEmpty();
        notes.Unreleased.ShouldBe([new ReleaseEntry(ChangeKind.Added, "A key that is not released yet (#175)")]);
    }

    [Fact]
    public void ListAPreviewsEntriesTheRunningCopyLacks()
    {
        ReleaseNotes newest = Parsed("## Unreleased\n### Added\n- A key that opens the Northwind order (#171)\n- A filter for suppliers (#180)\n### Fixed\n- Renaming an order keeps its history (#169)\n### Internal\n- The order files are split (#181)\n## 0.21.0\n### Fixed\n- An older fix (#150)");
        ReleaseNotes running = Parsed("## Unreleased\n### Added\n- A key that opens the Northwind order (#171)\n### Fixed\n- Renaming an order keeps its history (#169)\n## 0.21.0\n### Fixed\n- An older fix (#150)");

        ReleaseSection preview = newest.PreviewSection(ReleaseVersions.Version("0.22.0-preview.73"), running);

        preview.Version.ShouldBe(ReleaseVersions.Version("0.22.0-preview.73"));
        preview.Entries.ShouldBe([new ReleaseEntry(ChangeKind.Added, "A filter for suppliers (#180)")]);
    }

    [Fact]
    public void MatchAnEntryOnlyUnderTheSameHeadingAndAnywhereInTheRunningCopy()
    {
        ReleaseNotes newest = Parsed("## Unreleased\n### Fixed\n- A filter for suppliers (#180)\n### Changed\n- The order list is sorted by date (#160)");
        ReleaseNotes running = Parsed("## Unreleased\n### Added\n- A filter for suppliers (#180)\n## 0.21.0\n### Changed\n- The order list is sorted by date (#160)");

        newest.PreviewSection(ReleaseVersions.Version("0.22.0-preview.2"), running).Entries.ShouldBe([new ReleaseEntry(ChangeKind.Fixed, "A filter for suppliers (#180)")]);
    }

    [Fact]
    public void ListEveryPreviewEntryWithoutTheRunningCopysNotes()
    {
        ReleaseNotes newest = Parsed("## Unreleased\n### Added\n- A filter for suppliers (#180)\n### Internal\n- The order files are split (#181)");

        newest.PreviewSection(ReleaseVersions.Version("0.22.0-preview.2"), ReleaseNotes.None).Entries.ShouldBe([new ReleaseEntry(ChangeKind.Added, "A filter for suppliers (#180)")]);
    }

    [Fact]
    public void HaveNoUnreleasedEntriesWhenThereAreNone()
    {
        ReleaseNotes.None.Unreleased.ShouldBeEmpty();
        Parsed("## 0.21.0\n### Added\n- A key (#171)").Unreleased.ShouldBeEmpty();
    }

    [Fact]
    public void ChooseTheStableSectionsBetweenTwoVersionsNewestFirst()
    {
        ReleaseNotes notes = Parsed(Changelog);

        IReadOnlyList<ReleaseSection> between = notes.Between(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0"));

        between.Select(section => section.Version.ToString()).ShouldBe(["0.21.0", "0.20.0"]);
    }

    [Fact]
    public void ListEveryStableSectionUpToTheRunningVersionNewestFirst()
    {
        ReleaseNotes notes = Parsed(Changelog);

        notes.UpTo(ReleaseVersions.Version("0.20.0")).Select(section => section.Version.ToString()).ShouldBe(["0.20.0", "0.19.0"]);
    }

    [Fact]
    public void LeaveOutInternalEntriesUpToTheRunningVersion()
    {
        ReleaseNotes notes = Parsed(Changelog);

        notes.UpTo(ReleaseVersions.Version("0.21.0"))[0].Entries.Select(entry => entry.Kind).ShouldNotContain(ChangeKind.Internal);
    }

    [Fact]
    public void HoldTheRunningPreviewsOwnUnreleasedEntries()
    {
        ReleaseNotes notes = Parsed(Changelog);

        IReadOnlyList<ReleaseSection> own = notes.OwnUnreleased(ReleaseVersions.Version("0.22.0-preview.2"));

        own.Single().Version.ShouldBe(ReleaseVersions.Version("0.22.0-preview.2"));
        own.Single().Entries.ShouldBe([new ReleaseEntry(ChangeKind.Added, "A key that is not released yet (#175)")]);
    }

    [Fact]
    public void HoldNoOwnSectionWhenTheUnreleasedEntriesAreAllInternal()
    {
        ReleaseNotes notes = Parsed("## Unreleased\n### Internal\n- A refactor (#1)\n## 0.21.0\n### Fixed\n- A fix (#2)");

        notes.OwnUnreleased(ReleaseVersions.Version("0.22.0-preview.2")).ShouldBeEmpty();
    }

    [Fact]
    public void HoldNoOwnSectionForAReleasedVersion()
    {
        ReleaseNotes notes = Parsed(Changelog);

        notes.OwnUnreleased(ReleaseVersions.Version("0.21.0")).ShouldBeEmpty();
    }

    [Fact]
    public void PutTheNewestSectionFirstWhateverTheOrderInTheFile()
    {
        ReleaseNotes notes = Parsed("## 0.20.0\n### Fixed\n- Older (#1)\n## 0.21.0\n### Fixed\n- Newer (#2)");

        notes.Between(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.21.0")).Select(section => section.Version.ToString()).ShouldBe(["0.21.0", "0.20.0"]);
    }

    [Fact]
    public void LeaveOutSectionsAboveTheVersionUpdatedTo()
    {
        ReleaseNotes notes = Parsed(Changelog);

        notes.Between(ReleaseVersions.Version("0.19.0"), ReleaseVersions.Version("0.20.0")).Select(section => section.Version.ToString()).ShouldBe(["0.20.0"]);
    }

    [Fact]
    public void LeaveOutInternalEntries()
    {
        ReleaseNotes notes = Parsed(Changelog);

        ReleaseSection newest = notes.Between(ReleaseVersions.Version("0.20.0"), ReleaseVersions.Version("0.21.0")).Single();

        newest.Entries.Select(entry => entry.Kind).ShouldBe([ChangeKind.Added, ChangeKind.Fixed]);
    }

    [Fact]
    public void DropControlCharactersFromEachLine()
    {
        ReleaseNotes notes = Parsed("## 0.21.0\n### Fixed\n- The title \u001b]2;owned\u0007stays put (#171)\n");

        notes.Sections.Single().Entries.Single().Text.ShouldBe("The title ]2;ownedstays put (#171)");
    }

    [Fact]
    public void SkipLinesItDoesNotUnderstand()
    {
        const string text = """
            ## 0.21.0
            Some prose about the release.
            - An entry before any heading (#1)
            ### Added
            - A real entry (#171)
            | Column | Value |
            |--------|-------|
            ### Thanks
            - Under a heading of an unknown kind (#2)
            ### 3
            - Under a heading that is a number (#3)
            ## Not a version
            ### Added
            - Under a section that is not a version (#4)
            """;

        ReleaseNotes notes = Parsed(text);

        notes.Sections.Single().Entries.ShouldBe([new ReleaseEntry(ChangeKind.Added, "A real entry (#171)")]);
    }

    private static ReleaseNotes Parsed(string text)
    {
        ReleaseNotes.TryParse(text, out ReleaseNotes? notes).ShouldBeTrue();

        return notes;
    }

    [Fact]
    public void IncludeTheReleaseAPreviewLeadsTo()
    {
        ReleaseNotes notes = Parsed(Changelog);

        IReadOnlyList<ReleaseSection> between = notes.Between(ReleaseVersions.Version("0.21.0-preview.2"), ReleaseVersions.Version("0.21.0"));

        between.Select(section => section.Version.ToString()).ShouldBe(["0.21.0"]);
    }
}