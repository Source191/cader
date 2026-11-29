namespace Source191.Cader.Domain;

/// <summary>Which releases a copy of Cader follows, as <see cref="UpdateCheckRule"/> applies it.</summary>
public enum UpdateChannel
{
    /// <summary>Stable releases only, for a stable running version; a prerelease neither checks nor is offered.</summary>
    Stable,

    /// <summary>Every release, previews included: a script install made with <c>install.ps1 -Prerelease</c>.</summary>
    Preview,

    /// <summary>None: a local build never checks and is told to rerun <c>tools\install-local.ps1</c>.</summary>
    Local,
}