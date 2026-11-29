namespace Source191.Cader.Domain;

/// <summary>
/// How this copy of Cader was installed, which decides where the update check asks and what the update key does:
/// <c>Application\InstallKinds</c> tells them apart from the folder the program really runs from and its version.
/// </summary>
public enum InstallKind
{
    /// <summary>A winget package, upgraded with <c>winget upgrade</c>.</summary>
    Winget,

    /// <summary>The install script's <c>%LOCALAPPDATA%\Programs\Cader</c>, updated by rerunning the <c>install.ps1</c> beside it.</summary>
    Script,

    /// <summary>A build of <c>tools\install-local.ps1</c>, which follows no releases.</summary>
    LocalBuild,

    /// <summary>A zip extracted anywhere else, which cannot update itself.</summary>
    ByHand,
}