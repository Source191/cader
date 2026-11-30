namespace Source191.Cader.Domain;

/// <summary>What the console knows about a newer release of itself: nothing to offer because the check is off, up to date, or one to update to.</summary>
public closed record UpdateStatus
{
    /// <summary>The check is turned off, or this is a development build (a prerelease or an unknown version), which never checks.</summary>
    public sealed record Off : UpdateStatus;

    public sealed record UpToDate(ReleaseVersion Current) : UpdateStatus;

    /// <summary>A build of <c>tools\install-local.ps1</c>, which follows no releases and is updated by running that script again.</summary>
    public sealed record LocalBuild : UpdateStatus;

    public sealed record Available(ReleaseVersion Current, ReleaseVersion Newest) : UpdateStatus;
}