using Source191.Cader.Application.Effects;

namespace Source191.Cader.Application.Actions;

/// <summary>
/// This copy cannot update itself (a hand install, or a script install missing its script or PowerShell 7), so no update tab
/// was opened and the console stays.
/// </summary>
public closed record UpdateByHandOutcome : Outcome
{
    /// <summary>The newest release's page was handed to the default browser, to download it there.</summary>
    public sealed record Opened(string Newest) : UpdateByHandOutcome;

    /// <summary>Windows could not open the page; the reason is the desktop's own sentence.</summary>
    public sealed record NotOpened(string Newest, string Reason) : UpdateByHandOutcome;

    /// <summary>A build of <c>tools\install-local.ps1</c>, which follows no releases: nothing is opened.</summary>
    public sealed record LocalBuild : UpdateByHandOutcome;
}
