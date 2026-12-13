using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Source191.Cader.Adapters.Packages;

/// <summary>
/// Cader's own GitHub releases, for a copy winget did not install, through GitHub's
/// <see href="https://docs.github.com/rest/releases/releases">releases API</see>. On the stable channel it asks for the
/// latest release, which GitHub answers with the newest stable one; on the preview channel for a hundred, GitHub's largest
/// page, previews included, as GitHub's order is not version order. A tag reaches a version only through
/// <see cref="ReleaseVersion.TryParse"/>, its leading <c>v</c> dropped; a draft is never listed. Release notes come from <see cref="ReleaseChangelog"/>. The package id names winget's package and
/// is not needed here. Any failure, a rate limit or an unreadable reply answers nothing learned.
/// </summary>
public sealed class GitHubReleaseVersions(ToolVersion version, UpdateChannel channel, HttpMessageHandler handler) : IPackageVersions, IDisposable
{
    private static readonly Uri Repository = new("https://api.github.com/repos/Source191/cader/");

    private readonly HttpClient client = GitHubClient.For(version, handler);

    public async Task<VersionListing> ListAsync(string packageId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        bool previews = channel is UpdateChannel.Preview;
        try
        {
            using HttpRequestMessage request = new(HttpMethod.Get, new Uri(Repository, previews ? "releases?per_page=100" : "releases/latest"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new VersionListing.NothingLearned();
            }

            await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);

            return previews
                ? Listing(await JsonSerializer.DeserializeAsync<IReadOnlyList<Release?>>(body, JsonSerializerOptions.Web, cancellationToken))
                : Latest(await JsonSerializer.DeserializeAsync<Release>(body, JsonSerializerOptions.Web, cancellationToken));
        }
        catch (HttpRequestException)
        {
            return new VersionListing.NothingLearned();
        }
        catch (TaskCanceledException)
        {
            return new VersionListing.NothingLearned();
        }
        catch (JsonException)
        {
            return new VersionListing.NothingLearned();
        }
    }

    public Task<PackageNotes> NotesAsync(string packageId, ReleaseVersion version, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        return ReleaseChangelog.NotesAsync(client, version, cancellationToken);
    }

    public void Dispose() => client.Dispose();

    /// <summary>The latest release, listed only when it is a published stable release whose tag reads as a stable version.</summary>
    private static VersionListing Latest(Release? release)
    {
        if (release is not { TagName: string tag, Draft: false, Prerelease: false }
            || !ReleaseVersion.TryParse(WithoutV(tag), out ReleaseVersion? parsed)
            || parsed.IsPrerelease)
        {
            return new VersionListing.NothingLearned();
        }

        return new VersionListing.Listed([parsed.ToString()]);
    }

    /// <summary>Every release that is not a draft and whose tag reads as a version, previews included; any other tag is skipped.</summary>
    private static VersionListing Listing(IReadOnlyList<Release?>? releases)
    {
        if (releases is null || !releases.All(release => release is { TagName: not null, Draft: not null }))
        {
            return new VersionListing.NothingLearned();
        }

        IReadOnlyList<string> versions = [.. releases
            .OfType<Release>()
            .Where(release => release.Draft is false)
            .Select(release => WithoutV(release.TagName ?? string.Empty))
            .Where(tag => ReleaseVersion.TryParse(tag, out _))];

        return new VersionListing.Listed(versions);
    }

    private static string WithoutV(string tag) => tag.StartsWith('v') ? tag[1..] : tag;

    private sealed record Release([property: JsonPropertyName("tag_name")] string? TagName, bool? Draft, bool? Prerelease);
}