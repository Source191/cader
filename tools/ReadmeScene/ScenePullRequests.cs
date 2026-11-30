using Source191.Cader.Domain;
using System.Globalization;
using System.Text.Json;

namespace Source191.Cader.ReadmeScene;

/// <summary>What <c>gh pr list</c> and <c>az repos pr list</c> answer for a scene repository or one branch of it, in each CLI's own JSON.</summary>
public sealed class ScenePullRequests(Scene scene, TimeProvider clock)
{
    public string GitHubJson(string ownerAndName, Func<string, bool> isBranch)
    {
        object[] rows = [.. For(isBranch, remote => remote is RemoteRepository.GitHub gitHub && $"{gitHub.Owner}/{gitHub.Name}" == ownerAndName)
            .Select(pullRequest => new
            {
                number = pullRequest.Number,
                url = $"https://github.com/{ownerAndName}/pull/{pullRequest.Number}",
                state = pullRequest.State switch
                {
                    ScenePullRequestState.Merged or ScenePullRequestState.Completed => "MERGED",
                    ScenePullRequestState.Closed or ScenePullRequestState.Abandoned => "CLOSED",
                    ScenePullRequestState.Open or ScenePullRequestState.Draft => "OPEN",
                },
                isDraft = pullRequest.State == ScenePullRequestState.Draft,
                headRefName = pullRequest.Branch,
                createdAt = Iso(pullRequest),
            })];

        return JsonSerializer.Serialize(rows);
    }

    public string AzureDevOpsJson(string organisation, string project, string name, Func<string, bool> isBranch)
    {
        object[] rows = [.. For(isBranch, remote => remote is RemoteRepository.AzureDevOps azure && azure.Organisation == organisation && azure.Project == project && azure.Name == name)
            .Select(pullRequest => new
            {
                pullRequestId = pullRequest.Number,
                sourceRefName = $"refs/heads/{pullRequest.Branch}",
                status = pullRequest.State switch
                {
                    ScenePullRequestState.Merged or ScenePullRequestState.Completed => "completed",
                    ScenePullRequestState.Closed or ScenePullRequestState.Abandoned => "abandoned",
                    ScenePullRequestState.Open or ScenePullRequestState.Draft => "active",
                },
                isDraft = pullRequest.State == ScenePullRequestState.Draft,
                creationDate = Iso(pullRequest),
            })];

        return JsonSerializer.Serialize(rows);
    }

    private IEnumerable<ScenePullRequest> For(Func<string, bool> isBranch, Func<RemoteRepository, bool> isRemote) =>
        scene.PullRequests.Where(pullRequest => isBranch(pullRequest.Branch) && scene.Repositories.Any(repository =>
            repository.Name == pullRequest.Repository && RemoteRepository.TryParse(repository.Remote, out RemoteRepository? remote) && isRemote(remote)));

    private string Iso(ScenePullRequest pullRequest) => pullRequest.OpenedAt(clock).ToString("O", CultureInfo.InvariantCulture);
}