using Source191.Cader.Domain;

namespace Source191.Cader.Ports;

/// <summary>
/// The boundary to the hosts' CLIs (gh for GitHub, az for Azure DevOps). One call lists a repository's latest pull
/// requests, or those of one of its branches; neither throws for a missing or signed-out CLI, answering Unavailable instead.
/// </summary>
public interface IPullRequests
{
    /// <summary>How many of a repository's latest pull requests one repository listing asks for: gh's and az's usual page.</summary>
    public const int RepositoryListingSize = 100;

    Task<PullRequestListing> ListRepositoryAsync(RemoteRepository repository, FolderPath checkout, CancellationToken cancellationToken);

    Task<PullRequestListing> ListAsync(RemoteRepository repository, FolderPath checkout, BranchName branch, CancellationToken cancellationToken);
}