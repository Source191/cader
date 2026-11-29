namespace Source191.Cader.Application;

/// <summary>Where the update check asks for the newest release; the composition builds the matching <c>IPackageVersions</c>.</summary>
public enum UpdateSource
{
    /// <summary>winget-pkgs' manifest folders: only what winget can install.</summary>
    WingetCommunity,

    /// <summary>Cader's own GitHub releases.</summary>
    GitHubReleases,
}