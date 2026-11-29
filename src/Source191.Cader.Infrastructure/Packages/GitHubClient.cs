using Source191.Cader.Domain;
using System.Net.Http.Headers;

namespace Source191.Cader.Adapters.Packages;

/// <summary>
/// The client both update sources ask GitHub with: one anonymous request at a time with a 3 second timeout and a
/// <c>Cader/&lt;version&gt;</c> user agent, which GitHub requires.
/// </summary>
public static class GitHubClient
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    public static HttpClient For(ToolVersion version, HttpMessageHandler handler)
    {
        HttpClient client = new(handler) { Timeout = Timeout };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Cader", version.Text));

        return client;
    }
}