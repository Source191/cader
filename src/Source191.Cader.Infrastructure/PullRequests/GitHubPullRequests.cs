using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Globalization;
using System.Text.Json;

namespace Source191.Cader.Adapters.PullRequests;

/// <summary>
/// Lists a GitHub repository's latest pull requests, or one branch's, with
/// <see href="https://cli.github.com/manual/gh_pr_list">gh pr list</see>, run by the full path of gh.exe (missing when
/// it is not on the PATH, which reads as the CLI missing). The only place gh's words are read:
/// <see href="https://cli.github.com/manual/gh_help_exit-codes">exit code 4</see> (and its gh auth login hint) is not
/// signed in, a gh that cannot start is missing, anything else failed.
/// </summary>
public sealed class GitHubPullRequests(IProcessRunner processes, ProgramLocation gh)
{
    private const int NotSignedInExitCode = 4;
    private const string Fields = "number,url,state,isDraft,isCrossRepository,headRefName,headRefOid,createdAt,closedAt";

    public Task<PullRequestListing> ListAsync(RemoteRepository.GitHub repository, FolderPath checkout, BranchName branch, CancellationToken cancellationToken) => gh switch
    {
        ProgramLocation.Found found => ListAsync(found.Path, repository, checkout, branch, cancellationToken),
        ProgramLocation.Missing => Task.FromResult<PullRequestListing>(new PullRequestListing.Unavailable(PullRequestGap.CliMissing)),
    };

    /// <summary>The repository's latest pull requests in every state, each row carrying its own branch.</summary>
    public Task<PullRequestListing> ListRepositoryAsync(RemoteRepository.GitHub repository, FolderPath checkout, CancellationToken cancellationToken) => gh switch
    {
        ProgramLocation.Found found => RunAsync(found.Path, checkout, ["pr", "list", "--repo", $"{repository.Owner}/{repository.Name}", "--state", "all", "--limit", IPullRequests.RepositoryListingSize.ToString(CultureInfo.InvariantCulture), "--json", Fields], cancellationToken),
        ProgramLocation.Missing => Task.FromResult<PullRequestListing>(new PullRequestListing.Unavailable(PullRequestGap.CliMissing)),
    };

    private Task<PullRequestListing> ListAsync(string executable, RemoteRepository.GitHub repository, FolderPath checkout, BranchName branch, CancellationToken cancellationToken) =>
        RunAsync(executable, checkout, ["pr", "list", "--repo", $"{repository.Owner}/{repository.Name}", "--head", branch.Value, "--state", "all", "--limit", "20", "--json", Fields], cancellationToken);

    private Task<PullRequestListing> RunAsync(string executable, FolderPath checkout, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        CliListing.RunAsync(processes, new ProcessRequest(executable, arguments, new WorkingFolder.At(checkout.Value)), Read, cancellationToken);

    private static PullRequestListing Read(ProcessResult result) => result switch
    {
        { ExitCode: 0 } => PullRequestListingJson.Rows(result.StandardOutput, Row),
        { ExitCode: NotSignedInExitCode } => new PullRequestListing.Unavailable(PullRequestGap.NotSignedIn),
        _ when result.StandardError.Contains("gh auth login", StringComparison.Ordinal) => new PullRequestListing.Unavailable(PullRequestGap.NotSignedIn),
        _ => new PullRequestListing.Unavailable(PullRequestGap.Failed),
    };

    /// <summary>
    /// A row whose link is not https is left out: the link is handed to the shell to open, so only a web page is accepted.
    /// So is a fork's: <c>--head</c> matches the branch name alone, and a fork's branch is not this repository's.
    /// </summary>
    private static BranchPullRequest? Row(JsonElement item)
    {
        PullRequestState? state = State(item.GetProperty("state").GetString(), item.GetProperty("isDraft").GetBoolean());
        if (state is null
            || (item.TryGetProperty("isCrossRepository", out JsonElement fork) && fork.ValueKind is JsonValueKind.True)
            || !BranchName.TryParse(item.GetProperty("headRefName").GetString(), out BranchName? branch)
            || !Uri.TryCreate(item.GetProperty("url").GetString(), UriKind.Absolute, out Uri? url)
            || url.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        DateTimeOffset createdAt = DateTimeOffset.Parse(item.GetProperty("createdAt").GetString() ?? string.Empty, CultureInfo.InvariantCulture);

        return new BranchPullRequest(branch, new PullRequest(PullRequestHost.GitHub, item.GetProperty("number").GetInt32(), url, state.Value, createdAt, PullRequestListingJson.HeadCommitIn(item, "headRefOid"), PullRequestListingJson.FinishedIn(item, "closedAt", state.Value)));
    }

    private static PullRequestState? State(string? state, bool isDraft) => state switch
    {
        "OPEN" when isDraft => PullRequestState.Draft,
        "OPEN" => PullRequestState.Open,
        "MERGED" => PullRequestState.Merged,
        "CLOSED" => PullRequestState.Closed,
        _ => null,
    };
}