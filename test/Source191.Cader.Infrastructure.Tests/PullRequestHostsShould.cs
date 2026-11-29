using Source191.Cader.Adapters.PullRequests;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Infrastructure.Tests;

public sealed class PullRequestHostsShould : IDisposable
{
    private const string Az = @"C:\Users\me\az\az.cmd";

    private static readonly FolderPath Checkout = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders");

    private readonly FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, "[]", string.Empty));
    private readonly string folder = Path.Combine(Path.GetTempPath(), "test-az-" + Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData("gh")]
    [InlineData(Az)]
    public async Task SendEachRemoteToItsHost(string expected)
    {
        RemoteRepository repository = expected == "gh" ? new RemoteRepository.GitHub("northwind", "Northwind.Orders") : new RemoteRepository.AzureDevOps("northwind", "Trading", "Northwind.Orders");
        PullRequestHosts hosts = new(new GitHubPullRequests(processes, new ProgramLocation.Found("gh")), new AzureDevOpsPullRequests(processes, new ProgramLocation.Found(Az)));

        PullRequestListing listing = await hosts.ListAsync(repository, Checkout, BranchName.From("fix-123"), CancellationToken.None);

        processes.CapturedRequests.Single().FileName.ShouldBe(expected);
        listing.ShouldBeOfType<PullRequestListing.Listed>().PullRequests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("gh")]
    [InlineData(Az)]
    public async Task SendEachRepositoryListingToItsHost(string expected)
    {
        RemoteRepository repository = expected == "gh" ? new RemoteRepository.GitHub("northwind", "Northwind.Orders") : new RemoteRepository.AzureDevOps("northwind", "Trading", "Northwind.Orders");
        PullRequestHosts hosts = new(new GitHubPullRequests(processes, new ProgramLocation.Found("gh")), new AzureDevOpsPullRequests(processes, new ProgramLocation.Found(Az)));

        PullRequestListing listing = await hosts.ListRepositoryAsync(repository, Checkout, CancellationToken.None);

        processes.CapturedRequests.Single().ShouldSatisfyAllConditions(
            request => request.FileName.ShouldBe(expected),
            request => request.Arguments.ShouldContain("100"));
        listing.ShouldBeOfType<PullRequestListing.Listed>().PullRequests.ShouldBeEmpty();
    }

    [Fact]
    public void LocateAzCmdOnThePathAsAProgramLocation()
    {
        string bin = Path.Combine(folder, "wbin");
        string later = Path.Combine(folder, "later");
        Directory.CreateDirectory(bin);
        Directory.CreateDirectory(later);
        File.WriteAllText(Path.Combine(bin, "az.cmd"), "@echo off");
        File.WriteAllText(Path.Combine(later, "az.cmd"), "@echo off");

        AzureCliExecutable.Locate([Path.Combine(folder, "missing"), bin, later]).ShouldBe(new ProgramLocation.Found(Path.Combine(bin, "az.cmd")), "the first PATH folder holding az.cmd wins");
        AzureCliExecutable.Locate([Path.Combine(folder, "missing")]).ShouldBe(new ProgramLocation.Missing());
        AzureCliExecutable.Locate([]).ShouldBe(new ProgramLocation.Missing());
    }

    [Fact]
    public void FindAzOnlyInFullPathFolders()
    {
        string relativeName = "test-az-relative-" + Guid.NewGuid().ToString("N");
        string relative = Path.Combine(Environment.CurrentDirectory, relativeName);
        string full = Path.Combine(folder, "full");
        Directory.CreateDirectory(relative);
        Directory.CreateDirectory(full);
        File.WriteAllText(Path.Combine(relative, "az.cmd"), "@echo off");
        File.WriteAllText(Path.Combine(full, "az.cmd"), "@echo off");

        try
        {
            AzureCliExecutable.Locate([relativeName, full]).ShouldBe(new ProgramLocation.Found(Path.Combine(full, "az.cmd")), "a relative PATH entry is never searched, even when it holds az.cmd");
        }
        finally
        {
            Directory.Delete(relative, recursive: true);
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}