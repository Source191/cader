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
    private static readonly ReleaseVersion Current = ReleaseVersions.Version("0.9.0");

    private readonly FakeWindowsTerminal terminal = new();
    private readonly FakeDesktop desktop = new();
    private readonly InMemoryState state = new();
    private readonly FakeFolders folders = new FakeFolders().WithFile(ScriptFolder + @"\install.ps1", "# install");

    [Fact]
    public async Task OpenTheWingetUpdateTabForAWingetInstall()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.Winget, winget: new ProgramLocation.Found(Winget)));

        Outcome outcome = await handler.HandleAsync(Update("0.10.0"), CancellationToken.None);

        TabLaunch tab = terminal.Opened.Single();
        tab.Title.ShouldBe("Update Cader");
        tab.StartingDirectory.ShouldBe(Home);
        tab.Script.ShouldContain("Updating Cader 0.9.0 to 0.10.0: waiting for Cader to close.");
        tab.Script.ShouldContain("Wait-Process -Id '4242'");
        tab.Script.ShouldContain($"& '{Winget}' 'upgrade'");
        tab.Script.ShouldContain($"& '{FakeWindowsTerminal.Wt}' '-w' '0' 'new-tab' '--startingDirectory' 'C:\\Users\\me' '{OwnExecutable}'; exit");
        outcome.ShouldBe(new UpdateStartedOutcome("0.10.0"));
    }

    [Theory]
    [InlineData(InstallKind.Winget)]
    [InlineData(InstallKind.Script)]
    public async Task RecordTheStableReleaseUpdatedToAsTheLastRunOnceTheTabOpened(InstallKind kind)
    {
        StartUpdateHandler handler = Handler(Own(kind, winget: new ProgramLocation.Found(Winget), powerShell: new ProgramLocation.Found(PowerShell)));

        await handler.HandleAsync(Update("0.10.0"), CancellationToken.None);

        (await state.ReadLastRunAsync()).ShouldBe(new LastRun.Ran(ReleaseVersions.Version("0.10.0")), "its notes were shown before the update, so its first start says nothing");
    }

    [Fact]
    public async Task RecordNoLastRunForAPrerelease()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.Script, UpdateChannel.Preview, powerShell: new ProgramLocation.Found(PowerShell)));

        await handler.HandleAsync(Update("0.23.0-preview.3"), CancellationToken.None);

        state.LastRunWrites.ShouldBe(0);
    }

    [Fact]
    public async Task OpenNoTabForAWingetInstallWithoutWinget()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.Winget));

        Outcome outcome = await handler.HandleAsync(Update("0.21.0"), CancellationToken.None);

        terminal.Opened.ShouldBeEmpty();
        state.LastRunWrites.ShouldBe(0);
        outcome.ShouldBe(new WingetMissingOutcome(ReleaseVersions.Version("0.21.0")));
    }

    [Fact]
    public async Task RunTheInstalledScriptForAScriptInstall()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.Script, powerShell: new ProgramLocation.Found(PowerShell)));

        Outcome outcome = await handler.HandleAsync(Update("0.22.0"), CancellationToken.None);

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

        await handler.HandleAsync(Update("0.23.0-preview.3"), CancellationToken.None);

        terminal.Opened.Single().Script.ShouldContain("'-SkipPrerequisites' '-Prerelease'");
    }

    [Fact]
    public async Task OpenTheReleasePageForAScriptInstallWithoutPowerShell()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.Script));

        Outcome outcome = await handler.HandleAsync(Update("0.22.0"), CancellationToken.None);

        terminal.Opened.ShouldBeEmpty();
        desktop.Opened.ShouldBe(["https://github.com/Source191/cader/releases/tag/v0.22.0"]);
        outcome.ShouldBe(new UpdateByHandOutcome.Opened("0.22.0"));
    }

    [Fact]
    public async Task OpenTheReleasePageForAScriptInstallMissingItsScript()
    {
        StartUpdateHandler handler = new(terminal, desktop, new FakeFolders().WithDirectory(ScriptFolder), state, Scripts(), Own(InstallKind.Script, powerShell: new ProgramLocation.Found(PowerShell)));

        Outcome outcome = await handler.HandleAsync(Update("0.22.0"), CancellationToken.None);

        terminal.Opened.ShouldBeEmpty();
        outcome.ShouldBe(new UpdateByHandOutcome.Opened("0.22.0"));
    }

    [Fact]
    public async Task OpenTheReleasePageForAHandInstall()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.ByHand, winget: new ProgramLocation.Found(Winget), powerShell: new ProgramLocation.Found(PowerShell)));

        Outcome outcome = await handler.HandleAsync(Update("0.22.0"), CancellationToken.None);

        terminal.Opened.ShouldBeEmpty();
        desktop.Opened.ShouldBe(["https://github.com/Source191/cader/releases/tag/v0.22.0"]);
        state.LastRunWrites.ShouldBe(0);
        outcome.ShouldBe(new UpdateByHandOutcome.Opened("0.22.0"));
    }

    [Fact]
    public async Task SayWhyTheReleasePageDidNotOpen()
    {
        desktop.OpenFailure = new ProgramNotStartedException("PowerShell 7 (pwsh.exe) was not found on the PATH, so nothing can be opened.");
        StartUpdateHandler handler = Handler(Own(InstallKind.ByHand));

        Outcome outcome = await handler.HandleAsync(Update("0.22.0"), CancellationToken.None);

        outcome.ShouldBe(new UpdateByHandOutcome.NotOpened("0.22.0", "PowerShell 7 (pwsh.exe) was not found on the PATH, so nothing can be opened."));
    }

    [Fact]
    public async Task OpenNothingForALocalBuild()
    {
        StartUpdateHandler handler = Handler(Own(InstallKind.LocalBuild, winget: new ProgramLocation.Found(Winget), powerShell: new ProgramLocation.Found(PowerShell)));

        Outcome outcome = await handler.HandleAsync(Update("0.22.0"), CancellationToken.None);

        terminal.Opened.ShouldBeEmpty();
        desktop.Opened.ShouldBeEmpty();
        outcome.ShouldBe(new UpdateByHandOutcome.LocalBuild());
    }

    private static StartUpdate Update(string newest) => new(Current, ReleaseVersions.Version(newest));

    private static TabScripts Scripts() => new(@"C:\Users\me\.local\bin\claude.exe", OwnExecutable, TestSettings.Current());

    private static OwnProcess Own(InstallKind kind, UpdateChannel channel = UpdateChannel.Stable, ProgramLocation? winget = null, ProgramLocation? powerShell = null)
    {
        return new OwnProcess(4242, Home, kind, channel, FolderPath.From(ScriptFolder), winget ?? new ProgramLocation.Missing(), powerShell ?? new ProgramLocation.Missing());
    }

    private StartUpdateHandler Handler(OwnProcess own)
    {
        return new StartUpdateHandler(terminal, desktop, folders, state, Scripts(), own);
    }

    [Fact]
    public async Task RecordNoLastRunWhenTheUpdateTabIsRefused()
    {
        terminal.FailTheOpenWith = new TerminalException("Windows Terminal could not open the tab: 0x80070005");
        StartUpdateHandler handler = Handler(Own(InstallKind.Winget, winget: new ProgramLocation.Found(Winget), powerShell: new ProgramLocation.Found(PowerShell)));

        await Should.ThrowAsync<TerminalException>(() => handler.HandleAsync(Update("0.10.0"), CancellationToken.None));

        (await state.ReadLastRunAsync()).ShouldBe(new LastRun.Never());
    }
}