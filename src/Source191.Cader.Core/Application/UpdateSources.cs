using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>
/// Where the update check asks, by how Cader was installed: a winget install is offered only what winget can install, so
/// nothing changes for it when the package is approved; every other copy asks GitHub's releases (a local build never asks).
/// </summary>
public static class UpdateSources
{
    public static UpdateSource For(InstallKind kind) => kind switch
    {
        InstallKind.Winget => UpdateSource.WingetCommunity,
        InstallKind.Script => UpdateSource.GitHubReleases,
        InstallKind.ByHand => UpdateSource.GitHubReleases,
        InstallKind.LocalBuild => UpdateSource.GitHubReleases,
    };
}