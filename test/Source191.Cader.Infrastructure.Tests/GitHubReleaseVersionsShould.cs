using Source191.Cader.Adapters.Packages;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Net;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>Cader's own GitHub releases over a stub handler: no request ever leaves the machine.</summary>
public sealed class GitHubReleaseVersionsShould
{
    private const string Latest = """{ "tag_name": "v0.22.0", "draft": false, "prerelease": false, "name": "v0.22.0" }""";

    private const string Releases = """
        [
          { "tag_name": "v0.23.0-preview.3", "draft": true, "prerelease": true },
          { "tag_name": "v0.23.0-preview.2", "draft": false, "prerelease": true },
          { "tag_name": "v0.22.0", "draft": false, "prerelease": false },
          { "tag_name": "nightly", "draft": false, "prerelease": true }
        ]
        """;

    private static readonly ToolVersion Version = new("0.21.1");

    [Fact]
    public async Task ListTheLatestStableRelease()
    {
        StubHttpHandler handler = new(_ => StubHttpHandler.Json(Latest));
        using GitHubReleaseVersions releases = new(Version, UpdateChannel.Stable, handler);

        VersionListing listing = await releases.ListAsync("Source191.Cader", TestContext.Current.CancellationToken);

        listing.ShouldBeOfType<VersionListing.Listed>().Versions.ShouldBe(["0.22.0"]);
        HttpRequestMessage request = handler.Requests.Single();
        request.RequestUri.ShouldBe(new Uri("https://api.github.com/repos/Source191/cader/releases/latest"));
        request.Headers.UserAgent.ToString().ShouldBe("Cader/0.21.1");
        request.Headers.Accept.ToString().ShouldBe("application/vnd.github+json");
    }

    [Theory]
    [InlineData("""{ "tag_name": "v0.22.0", "draft": true, "prerelease": false }""")]
    [InlineData("""{ "tag_name": "v0.23.0-preview.1", "draft": false, "prerelease": true }""")]
    [InlineData("""{ "tag_name": "v0.23.0-preview.1", "draft": false, "prerelease": false }""")]
    [InlineData("""{ "tag_name": "latest", "draft": false, "prerelease": false }""")]
    [InlineData("""{ "draft": false, "prerelease": false }""")]
    [InlineData("""{ "tag_name": "v0.22.0" }""")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{ not json")]
    public async Task LearnNothingFromAnythingButAStableRelease(string body)
    {
        using GitHubReleaseVersions releases = new(Version, UpdateChannel.Stable, new StubHttpHandler(_ => StubHttpHandler.Json(body)));

        (await releases.ListAsync("Source191.Cader", TestContext.Current.CancellationToken)).ShouldBe(new VersionListing.NothingLearned());
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task LearnNothingWhenThereIsNoReleaseOrItIsRateLimited(HttpStatusCode status)
    {
        using GitHubReleaseVersions releases = new(Version, UpdateChannel.Stable, new StubHttpHandler(_ => new HttpResponseMessage(status)));

        (await releases.ListAsync("Source191.Cader", TestContext.Current.CancellationToken)).ShouldBe(new VersionListing.NothingLearned());
    }

    [Fact]
    public async Task LearnNothingWhenTheRequestFailsOrTimesOut()
    {
        using GitHubReleaseVersions failing = new(Version, UpdateChannel.Stable, new StubHttpHandler(_ => throw new HttpRequestException("no network")));
        using GitHubReleaseVersions slow = new(Version, UpdateChannel.Preview, new StubHttpHandler(_ => throw new TaskCanceledException("timed out", new TimeoutException())));

        (await failing.ListAsync("Source191.Cader", TestContext.Current.CancellationToken)).ShouldBe(new VersionListing.NothingLearned());
        (await slow.ListAsync("Source191.Cader", TestContext.Current.CancellationToken)).ShouldBe(new VersionListing.NothingLearned());
    }

    [Fact]
    public async Task ListEveryReleaseThatIsNotADraftOnThePreviewChannel()
    {
        StubHttpHandler handler = new(_ => StubHttpHandler.Json(Releases));
        using GitHubReleaseVersions releases = new(Version, UpdateChannel.Preview, handler);

        VersionListing listing = await releases.ListAsync("Source191.Cader", TestContext.Current.CancellationToken);

        listing.ShouldBeOfType<VersionListing.Listed>().Versions.ShouldBe(["0.23.0-preview.2", "0.22.0"]);
        handler.Requests.Single().RequestUri.ShouldBe(new Uri("https://api.github.com/repos/Source191/cader/releases?per_page=30"));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("""{ "tag_name": "v0.22.0", "draft": false }""")]
    [InlineData("""[ null ]""")]
    [InlineData("""[ { "draft": false } ]""")]
    public async Task LearnNothingFromAnUnreadableReleaseList(string body)
    {
        using GitHubReleaseVersions releases = new(Version, UpdateChannel.Preview, new StubHttpHandler(_ => StubHttpHandler.Json(body)));

        (await releases.ListAsync("Source191.Cader", TestContext.Current.CancellationToken)).ShouldBe(new VersionListing.NothingLearned());
    }

    [Fact]
    public async Task ReadTheNotesFromTheChangelogAtTheReleasesTag()
    {
        StubHttpHandler handler = new(_ => StubHttpHandler.Text("## 0.22.0\n### Added\n- Install with a script (#397)\n"));
        using GitHubReleaseVersions releases = new(Version, UpdateChannel.Stable, handler);

        PackageNotes notes = await releases.NotesAsync("Source191.Cader", ReleaseVersion.From("0.22.0"), TestContext.Current.CancellationToken);

        notes.ShouldBe(new PackageNotes.Read("## 0.22.0\n### Added\n- Install with a script (#397)\n"));
        HttpRequestMessage request = handler.Requests.Single();
        request.RequestUri.ShouldBe(new Uri("https://raw.githubusercontent.com/Source191/cader/v0.22.0/CHANGELOG.md"));
        request.Headers.UserAgent.ToString().ShouldBe("Cader/0.21.1");
    }

    [Fact]
    public async Task LearnNoNotesFromAMissingChangelog()
    {
        using GitHubReleaseVersions releases = new(Version, UpdateChannel.Stable, new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        (await releases.NotesAsync("Source191.Cader", ReleaseVersion.From("0.22.0"), TestContext.Current.CancellationToken)).ShouldBe(new PackageNotes.NothingLearned());
    }
}
