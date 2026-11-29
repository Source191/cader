using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Adapters.Packages;

/// <summary>A release's notes for both update sources: <c>CHANGELOG.md</c> as it stood at the release's tag, <c>v&lt;version&gt;</c>, in Cader's own repository.</summary>
public static class ReleaseChangelog
{
    private static readonly Uri Changelogs = new("https://raw.githubusercontent.com/Source191/cader/");

    /// <summary>The changelog as text; a failed, slow or refused request learns nothing.</summary>
    public static async Task<PackageNotes> NotesAsync(HttpClient client, ReleaseVersion version, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await client.GetAsync(new Uri(Changelogs, $"v{version}/CHANGELOG.md"), cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new PackageNotes.NothingLearned();
            }

            return new PackageNotes.Read(await response.Content.ReadAsStringAsync(cancellationToken));
        }
        catch (HttpRequestException)
        {
            return new PackageNotes.NothingLearned();
        }
        catch (TaskCanceledException)
        {
            return new PackageNotes.NothingLearned();
        }
    }
}