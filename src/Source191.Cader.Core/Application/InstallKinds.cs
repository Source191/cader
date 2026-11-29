using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>
/// How this copy was installed, from the folder the program really runs from (the composition follows winget's link to it)
/// and its version. A local build is told apart first: <c>tools\install-local.ps1</c> puts every build in
/// <c>%LOCALAPPDATA%\Cader\local</c>, a CI or prerelease zip from <c>-FromArtifact</c> included, and publishes a working copy as
/// <c>&lt;Version&gt;-local.&lt;timestamp&gt;</c>, which may be run from anywhere.
/// </summary>
public static class InstallKinds
{
    public static InstallKind Of(FolderPath program, ToolVersion running, FolderPath localAppData, FolderPath programFiles)
    {
        if (program.Equals(localAppData.Combine(@"Cader\local")) || IsLocalVersion(running))
        {
            return InstallKind.LocalBuild;
        }

        if (program.Equals(localAppData.Combine(@"Programs\Cader")))
        {
            return InstallKind.Script;
        }

        return program.IsUnder(localAppData.Combine(@"Microsoft\WinGet\Packages")) || program.IsUnder(programFiles.Combine(@"WinGet\Packages"))
            ? InstallKind.Winget
            : InstallKind.ByHand;
    }

    /// <summary>A version whose prerelease label starts with <c>local</c>, as <c>0.22.0-local.20261129101500</c>.</summary>
    private static bool IsLocalVersion(ToolVersion running) =>
        ReleaseVersion.TryParse(running.Text, out ReleaseVersion? version) && string.Equals(version.Prerelease.Split('.')[0], "local", StringComparison.Ordinal);
}