using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class StartUpdateHandlerShould
{
    private const string OwnExecutable = @"C:\Users\me\AppData\Local\Microsoft\WinGet\Links\cader.exe";
    private const string Winget = @"C:\Users\me\AppData\Local\Microsoft\WindowsApps\winget.exe";
    private const string PowerShell = @"C:\Program Files\PowerShell\7\pwsh.exe";
    private const string ScriptFolder = @"C:\Users\me\AppData\Local\Programs\Cader";
    private static readonly FolderPath Home = FolderPath.From(@"C:\Users\me");

    private readonly FakeWindowsTerminal terminal = new();
    private readonly FakeFolders folders = new FakeFolders().WithFile(ScriptFolder + @"\install.ps1", "# install");

    [Fact]
    public async Task OpenTheWingetUpdateTabForAWingetInstall()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.Winget, winget: new ProgramLocation.Found(Winget)));

        Outcome outcome = await handler.HandleAsync(new StartUpdate(ReleaseVersions.Version("0.10.0")), CancellationToken.None);

        TabLaunch tab = terminal.Opened.Single();
        tab.Title.ShouldBe("Update Cader");
        tab.StartingDirectory.ShouldBe(Home);
        tab.Script.ShouldContain("Wait-Process -Id '4242'");
        tab.Script.ShouldContain($"& '{Winget}' 'upgrade'");
        tab.Script.ShouldContain($"& '{FakeWindowsTerminal.Wt}' '-w' '0' 'new-tab' '--startingDirectory' 'C:\\Users\\me' '{OwnExecutable}'; exit");
        outcome.ShouldBe(new UpdateStartedOutcome("0.10.0"));
    }

    [Fact]
    public async Task OpenNoTabForAWingetInstallWithoutWinget()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.Winget));

        Outcome outcome = await handler.HandleAsync(new StartUpdate(ReleaseVersions.Version("0.21.0")), CancellationToken.None);

        terminal.Opened.ShouldBeEmpty();
        outcome.ShouldBe(new WingetMissingOutcome("0.21.0"));
    }

    [Fact]
    public async Task RunTheInstalledScriptForAScriptInstall()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.Script, powerShell: new ProgramLocation.Found(PowerShell)));

        Outcome outcome = await handler.HandleAsync(new StartUpdate(ReleaseVersions.Version("0.22.0")), CancellationToken.None);

        TabLaunch tab = terminal.Opened.Single();
        tab.Title.ShouldBe("Update Cader");
        tab.Script.ShouldContain($"Copy-Item -LiteralPath '{ScriptFolder}\\install.ps1' -Destination $installer");
        tab.Script.ShouldContain($"& '{PowerShell}' '-NoProfile' '-ExecutionPolicy' 'Bypass' '-File' $installer '-SkipPrerequisites'\n");
        tab.Script.ShouldNotContain("'upgrade'");
        tab.Script.ShouldContain($"& '{FakeWindowsTerminal.Wt}' '-w' '0' 'new-tab' '--startingDirectory' 'C:\\Users\\me' '{OwnExecutable}'; exit");
        outcome.ShouldBe(new UpdateStartedOutcome("0.22.0"));
    }

    [Fact]
    public async Task KeepAPreviewScriptInstallOnPreviews()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.Script, UpdateChannel.Preview, powerShell: new ProgramLocation.Found(PowerShell)));

        await handler.HandleAsync(new StartUpdate(ReleaseVersions.Version("0.23.0-preview.3")), CancellationToken.None);

        terminal.Opened.Single().Script.ShouldContain("'-SkipPrerequisites' '-Prerelease'");
    }

    [Fact]
    public async Task OpenNoTabForAScriptInstallWithoutPowerShell()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.Script));

        Outcome outcome = await handler.HandleAsync(new StartUpdate(ReleaseVersions.Version("0.22.0")), CancellationToken.None);

        terminal.Opened.ShouldBeEmpty();
        outcome.ShouldBe(new UpdateByHandOutcome("0.22.0"));
    }

    [Fact]
    public async Task OpenNoTabForAScriptInstallMissingItsScript()
    {
        StartUpdateHandler handler = new(terminal, new FakeFolders().WithDirectory(ScriptFolder), Scripts(), Own(InstallKind.Script, powerShell: new ProgramLocation.Found(PowerShell)));

        Outcome outcome = await handler.HandleAsync(new StartUpdate(ReleaseVersions.Version("0.22.0")), CancellationToken.None);

        terminal.Opened.ShouldBeEmpty();
        outcome.ShouldBe(new UpdateByHandOutcome("0.22.0"));
    }

    [Theory]
    [InlineData(InstallKind.ByHand)]
    [InlineData(InstallKind.LocalBuild)]
    public async Task OpenNoTabForAHandInstallOrALocalBuild(InstallKind kind)
    {
        StartUpdateHandler handler = Handler(Own(kind, winget: new ProgramLocation.Found(Winget), powerShell: new ProgramLocation.Found(PowerShell)));

        Outcome outcome = await handler.HandleAsync(new StartUpdate(ReleaseVersions.Version("0.22.0")), CancellationToken.None);

        terminal.Opened.ShouldBeEmpty();
        outcome.ShouldBe(new UpdateByHandOutcome("0.22.0"));
    }

    private static TabScripts Scripts() => new(@"C:\Users\me\.local\bin\claude.exe", OwnExecutable);

    private static OwnProcess Own(InstallKind kind, UpdateChannel channel = UpdateChannel.Stable, ProgramLocation? winget = null, ProgramLocation? powerShell = null)
    {
        return new OwnProcess(4242, Home, kind, channel, FolderPath.From(ScriptFolder), winget ?? new ProgramLocation.Missing(), powerShell ?? new ProgramLocation.Missing());
    }

    private StartUpdateHandler Handler(OwnProcess own)
    {
        return new StartUpdateHandler(terminal, folders, Scripts(), own);
    }
}