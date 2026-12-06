using Source191.Cader.Adapters.Packages;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Net;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>The winget community repository and GitHub adapter over a stub handler: no request ever leaves the machine.</summary>
public sealed class WingetPackageVersionsShould
{
    private const string Folders = """
        [
          { "name": "0.20.0", "type": "dir" },
          { "name": "0.21.0", "type": "dir" },
          { "name": "0.22.0-preview.1", "type": "dir" },
          { "name": "README.md", "type": "file" },
          { "name": "notes", "type": "dir" }
        ]
        """;

    private static readonly ToolVersion Version = new("0.9.0");

    [Fact]
    public async Task ListTheStableVersionFoldersOfThePackagesManifests()
    {
        StubHttpHandler handler = new(_ => StubHttpHandler.Json(Folders));
        using WingetPackageVersions packages = new(Version, handler);

        VersionListing listing = await packages.ListAsync("Source191.Cader", TestContext.Current.CancellationToken);

        listing.ShouldBeOfType<VersionListing.Listed>().Versions.ShouldBe(["0.20.0", "0.21.0"]);
        HttpRequestMessage request = handler.Requests.Single();
        request.RequestUri.ShouldBe(new Uri("https://api.github.com/repos/microsoft/winget-pkgs/contents/manifests/s/Source191/Cader"));
        request.Headers.UserAgent.ToString().ShouldBe("Cader/0.9.0");
        request.Headers.Accept.ToString().ShouldBe("application/vnd.github+json");
    }

    [Fact]
    public async Task ListNothingForAPackageWithNoVersionsYet()
    {
        using WingetPackageVersions packages = new(Version, new StubHttpHandler(_ => StubHttpHandler.Json("[]")));

        VersionListing listing = await packages.ListAsync("Source191.Cader", TestContext.Current.CancellationToken);

        listing.ShouldBeOfType<VersionListing.Listed>().Versions.ShouldBeEmpty();
    }

    [Fact]
    public async Task AnswerNothingLearnedWhenThePackageIsNotInTheRepository()
    {
        using WingetPackageVersions packages = new(Version, new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        (await packages.ListAsync("Source191.Cader", TestContext.Current.CancellationToken)).ShouldBe(new VersionListing.NothingLearned());
    }

    [Fact]
    public async Task AnswerNothingLearnedWhenRateLimited()
    {
        using WingetPackageVersions packages = new(Version, new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)));

        (await packages.ListAsync("Source191.Cader", TestContext.Current.CancellationToken)).ShouldBe(new VersionListing.NothingLearned());
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("{ \"name\": \"0.21.0\", \"type\": \"dir\" }")]
    [InlineData("[ { \"type\": \"dir\" } ]")]
    public async Task AnswerNothingLearnedForAnUnreadableListing(string body)
    {
        using WingetPackageVersions packages = new(Version, new StubHttpHandler(_ => StubHttpHandler.Json(body)));

        (await packages.ListAsync("Source191.Cader", TestContext.Current.CancellationToken)).ShouldBe(new VersionListing.NothingLearned());
    }

    [Fact]
    public async Task AnswerNothingLearnedWhenTheRequestFails()
    {
        using WingetPackageVersions packages = new(Version, new StubHttpHandler(_ => throw new HttpRequestException("no network")));

        (await packages.ListAsync("Source191.Cader", TestContext.Current.CancellationToken)).ShouldBe(new VersionListing.NothingLearned());
    }

    [Fact]
    public async Task AnswerNothingLearnedWhenTheRequestTimesOut()
    {
        using WingetPackageVersions packages = new(Version, new StubHttpHandler(_ => throw new TaskCanceledException("timed out", new TimeoutException())));

        (await packages.ListAsync("Source191.Cader", TestContext.Current.CancellationToken)).ShouldBe(new VersionListing.NothingLearned());
    }

    [Fact]
    public async Task ReadTheNotesFromTheChangelogAtTheReleasesTag()
    {
        StubHttpHandler handler = new(_ => StubHttpHandler.Text("## 0.21.0\n### Added\n- A key that opens the Northwind order (#171)\n"));
        using WingetPackageVersions packages = new(Version, handler);

        PackageNotes notes = await packages.NotesAsync("Source191.Cader", ReleaseVersion("0.21.0"), TestContext.Current.CancellationToken);

        notes.ShouldBe(new PackageNotes.Read("## 0.21.0\n### Added\n- A key that opens the Northwind order (#171)\n"));
        HttpRequestMessage request = handler.Requests.Single();
        request.RequestUri.ShouldBe(new Uri("https://raw.githubusercontent.com/Source191/cader/v0.21.0/CHANGELOG.md"));
        request.Headers.UserAgent.ToString().ShouldBe("Cader/0.9.0");
    }

    [Fact]
    public async Task LearnNothingFromAMissingChangelog()
    {
        using WingetPackageVersions packages = new(Version, new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        (await packages.NotesAsync("Source191.Cader", ReleaseVersion("0.21.0"), TestContext.Current.CancellationToken)).ShouldBe(new PackageNotes.NothingLearned());
    }

    [Fact]
    public async Task LearnNothingWhenTheNotesRequestTimesOut()
    {
        using WingetPackageVersions packages = new(Version, new StubHttpHandler(_ => throw new TaskCanceledException("timed out", new TimeoutException())));

        (await packages.NotesAsync("Source191.Cader", ReleaseVersion("0.21.0"), TestContext.Current.CancellationToken)).ShouldBe(new PackageNotes.NothingLearned());
    }

    [Fact]
    public async Task LearnNothingWhenTheNotesRequestFails()
    {
        using WingetPackageVersions packages = new(Version, new StubHttpHandler(_ => throw new HttpRequestException("no network")));

        (await packages.NotesAsync("Source191.Cader", ReleaseVersion("0.21.0"), TestContext.Current.CancellationToken)).ShouldBe(new PackageNotes.NothingLearned());
    }

    [Fact]
    public void GiveUpAfterThreeSeconds()
    {
        using HttpClientHandler handler = new();
        using HttpClient client = GitHubClient.For(Version, handler);

        client.Timeout.ShouldBe(TimeSpan.FromSeconds(3));
    }

    private static ReleaseVersion ReleaseVersion(string text)
    {
        Source191.Cader.Domain.ReleaseVersion.TryParse(text, out ReleaseVersion? version).ShouldBeTrue();

        return version;
    }
}