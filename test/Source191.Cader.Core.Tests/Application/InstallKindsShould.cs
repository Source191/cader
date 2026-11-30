using Source191.Cader.Application;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>How Cader was installed, from the folder it really runs from and its version.</summary>
public sealed class InstallKindsShould
{
    private static readonly FolderPath LocalAppData = FolderPath.From(@"C:\Users\me\AppData\Local");
    private static readonly FolderPath ProgramFiles = FolderPath.From(@"C:\Program Files");
    private static readonly ToolVersion Release = new("0.22.0");

    [Theory]
    [InlineData(@"C:\Users\me\AppData\Local\Programs\Cader")]
    [InlineData(@"C:\Users\me\AppData\Local\Programs\Cader\")]
    [InlineData(@"c:\users\ME\appdata\local\programs\cader")]
    public void SayTheInstallScriptsFolderIsAScriptInstall(string program)
    {
        Of(program, Release).ShouldBe(InstallKind.Script);
    }

    [Theory]
    [InlineData(@"C:\Users\me\AppData\Local\Microsoft\WinGet\Packages\Source191.Cader_winget")]
    [InlineData(@"C:\Program Files\WinGet\Packages\Source191.Cader__DefaultSource")]
    public void SayAWingetPackageFolderIsAWingetInstall(string program)
    {
        Of(program, Release).ShouldBe(InstallKind.Winget);
    }

    [Fact]
    public void SayTheLocalBuildsFolderIsALocalBuild()
    {
        Of(@"C:\Users\me\AppData\Local\Cader\local", Release).ShouldBe(InstallKind.LocalBuild, customMessage: "install-local.ps1 -FromArtifact puts a release's zip there too");
    }

    [Theory]
    [InlineData("0.22.0-local.20261129101500")]
    [InlineData("0.10.0-local")]
    public void SayALocalVersionIsALocalBuildWhereverItRuns(string version)
    {
        Of(@"C:\Users\me\source\repos\Northwind.Cader\artifacts\publish", new ToolVersion(version)).ShouldBe(InstallKind.LocalBuild);
        Of(@"C:\Users\me\AppData\Local\Programs\Cader", new ToolVersion(version)).ShouldBe(InstallKind.LocalBuild);
    }

    [Theory]
    [InlineData(@"C:\Users\me\tools\cader")]
    [InlineData(@"C:\Users\me\AppData\Local\Programs\Cader-old")]
    [InlineData(@"C:\Users\me\AppData\Local\Programs\Cader\bin")]
    [InlineData(@"C:\Users\me\AppData\Local\Cader\local-old")]
    [InlineData(@"C:\Users\me\AppData\Local\Microsoft\WinGet\Links")]
    [InlineData(@"C:\Program Files\Cader")]
    public void SayAnyOtherFolderIsAHandInstall(string program)
    {
        Of(program, Release).ShouldBe(InstallKind.ByHand);
    }

    [Fact]
    public void SayAPreviewIsNotALocalBuild()
    {
        Of(@"C:\Users\me\tools\cader", new ToolVersion("0.22.0-preview.66")).ShouldBe(InstallKind.ByHand);
    }

    private static InstallKind Of(string program, ToolVersion running) => InstallKinds.Of(FolderPath.From(program), running, LocalAppData, ProgramFiles);
}