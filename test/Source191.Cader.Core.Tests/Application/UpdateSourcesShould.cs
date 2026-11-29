using Source191.Cader.Application;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>Where the update check asks, by how Cader was installed.</summary>
public sealed class UpdateSourcesShould
{
    [Theory]
    [InlineData(InstallKind.Script)]
    [InlineData(InstallKind.ByHand)]
    [InlineData(InstallKind.LocalBuild)]
    public void AskGitHubsReleasesForAnythingButWinget(InstallKind kind)
    {
        UpdateSources.For(kind).ShouldBe(UpdateSource.GitHubReleases);
    }

    [Fact]
    public void AskTheWingetCommunityRepositoryForAWingetInstall()
    {
        UpdateSources.For(InstallKind.Winget).ShouldBe(UpdateSource.WingetCommunity, customMessage: "a winget install is offered only what winget can install");
    }
}
