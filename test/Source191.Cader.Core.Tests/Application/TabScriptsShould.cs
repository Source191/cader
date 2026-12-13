using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>Every tab the console opens: what it runs, where, under what title and in which colour.</summary>
public sealed class TabScriptsShould
{
    private const string Claude = @"C:\Users\me\.local\bin\claude.exe";
    private const string OwnExecutable = @"C:\Users\me\.dotnet\tools\cader.exe";
    private const string Winget = @"C:\Users\me\AppData\Local\Microsoft\WindowsApps\winget.exe";
    private const string PowerShell = @"C:\Program Files\PowerShell\7\pwsh.exe";

    private static readonly FolderPath Repository = FolderPath.From(@"C:\repos\Northwind.Orders");
    private static readonly ReleaseVersion Current = ReleaseVersions.Version("0.24.3");
    private static readonly ReleaseVersion Newest = ReleaseVersions.Version("0.25.0");

    private readonly CurrentSettings settings = TestSettings.Current();
    private readonly TabScripts scripts;
    private readonly FakeWindowsTerminal terminal = new();

    public TabScriptsShould()
    {
        scripts = new(Claude, OwnExecutable, settings);
    }

    [Fact]
    public void BuildTheAttachScript()
    {
        TabRegistration registration = TabRegistration.Pending(new TabOwner.ForJob(JobId.From("81cdb0f9")), TabPalette.Default[0], Fixtures.Noon);

        TabLaunch tab = scripts.Attach(JobId.From("81cdb0f9"), Listed.As("Refund retry policy"), Repository, registration);

        tab.Title.ShouldBe("Refund retry policy");
        tab.StartingDirectory.ShouldBe(Repository);
        tab.Colour.ShouldBe(TabPalette.Default[0]);
        tab.Script.ShouldContain($"& '{OwnExecutable}' 'claim-tab' '{registration.Id:N}'");
        tab.Script.ShouldContain("' $PID", customMessage: "the tab shell must pass its own process id, unquoted, so the registration outlives claim-tab");
        tab.Script.ShouldContain("Clear-Host", customMessage: "profile output must be cleared before the full-screen attach");
        tab.Script.ShouldContain($"& '{Claude}' 'attach' '81cdb0f9'");
        tab.Script.Split('\n')[^1].ShouldBe("if ($LASTEXITCODE -eq 0) { exit }", customMessage: "a detach, a stop or a removal ends the attach with 0 and the tab closes; a failed attach keeps its prompt");
    }

    [Fact]
    public async Task SkipTheProfileInASessionsTabUntilTheSettingRunsIt()
    {
        TabRegistration registration = TabRegistration.Pending(new TabOwner.ForJob(JobId.From("81cdb0f9")), TabPalette.Default[0], Fixtures.Noon);

        scripts.Attach(JobId.From("81cdb0f9"), Listed.As("Refund retry policy"), Repository, registration).Profile.ShouldBe(TabProfile.Skip);
        await settings.UpdateAsync(current => current.WithPowerShellProfile(true));

        scripts.Attach(JobId.From("81cdb0f9"), Listed.As("Refund retry policy"), Repository, registration).Profile.ShouldBe(TabProfile.Run, customMessage: "the setting is read as each tab opens, so a save applies to the next one");
    }

    [Fact]
    public async Task SkipTheProfileInTheTrustTabUntilTheSettingRunsIt()
    {
        scripts.Trust(Repository, TrustReturn.NewSession).Profile.ShouldBe(TabProfile.Skip);
        await settings.UpdateAsync(current => current.WithPowerShellProfile(true));

        scripts.Trust(Repository, TrustReturn.NewSession).Profile.ShouldBe(TabProfile.Run);
    }

    [Fact]
    public void RunTheProfileInTheUpdateTabsWhileSessionTabsSkipIt()
    {
        FolderPath home = FolderPath.From(@"C:\Users\me");

        settings.Value.RunPowerShellProfile.ShouldBeFalse();
        scripts.Update(4242, Current, Newest, home, Winget, terminal).Profile.ShouldBe(TabProfile.Run);
        scripts.ScriptUpdate(4242, Current, Newest, home, PowerShell, @"C:\Users\me\AppData\Local\Programs\Cader\install.ps1", prerelease: false, terminal).Profile.ShouldBe(TabProfile.Run);
    }

    [Fact]
    public void BuildTheShellScript()
    {
        FolderPath worktree = FolderPath.From(@"C:\repos\Northwind.Orders-fix-123");

        TabLaunch tab = TabScripts.Shell(worktree);

        tab.ShouldBe(new TabLaunch("Northwind.Orders-fix-123", TabPalette.Last, worktree, "Clear-Host", TabProfile.Run));
    }

    [Fact]
    public void WaitUpgradeWithWingetAndOpenCaderInAFreshTab()
    {
        FolderPath home = FolderPath.From(@"C:\Users\me");

        TabLaunch tab = scripts.Update(4242, Current, Newest, home, Winget, terminal);

        tab.Title.ShouldBe("Update Cader");
        tab.StartingDirectory.ShouldBe(home);
        string[] lines = tab.Script.Split('\n');
        lines[0].ShouldBe("Clear-Host", customMessage: "the profile's output must not be the first thing the tab shows");
        lines[1].ShouldBe("Write-Host 'Updating Cader 0.24.3 to 0.25.0: waiting for Cader to close.' -ForegroundColor Cyan");
        lines[2].ShouldBe("Wait-Process -Id '4242' -ErrorAction SilentlyContinue");
        lines[3].ShouldBe($"& '{Winget}' 'upgrade' '--id' 'Source191.Cader' '--exact' '--source' 'winget'", customMessage: "the upgrade must come from the source the check consulted, whatever other sources the machine has");
        lines[4].ShouldBe(
            $@"if ($LASTEXITCODE -eq 0) {{ & '{FakeWindowsTerminal.Wt}' '-w' '0' 'new-tab' '--startingDirectory' 'C:\Users\me' '{OwnExecutable}'; exit }} else {{ Write-Host {PowerShellScript.Quote(Wording.WingetUpdateFailedHint)} -ForegroundColor Yellow }}",
            customMessage: "the new Cader opens in a tab with no fixed title or colour, so it sets its own, and the update tab closes");
        lines.Length.ShouldBe(5);
    }

    [Fact]
    public void UpdateAScriptInstallWithACopyOfItsInstallScript()
    {
        FolderPath home = FolderPath.From(@"C:\Users\me");
        TabScripts installed = new(Claude, @"C:\Users\me\AppData\Local\Programs\Cader\cader.exe", settings);

        TabLaunch tab = installed.ScriptUpdate(4242, Current, Newest, home, PowerShell, @"C:\Users\me\AppData\Local\Programs\Cader\install.ps1", prerelease: false, terminal);

        tab.Title.ShouldBe("Update Cader");
        tab.StartingDirectory.ShouldBe(home);
        tab.Colour.ShouldBe(TabPalette.Last);
        tab.Script.Split('\n').ShouldBe([
            "Clear-Host",
            "Write-Host 'Updating Cader 0.24.3 to 0.25.0: waiting for Cader to close.' -ForegroundColor Cyan",
            "Wait-Process -Id '4242' -ErrorAction SilentlyContinue",
            "$installer = Join-Path ([IO.Path]::GetTempPath()) ('cader-install-' + [Guid]::NewGuid().ToString('N') + '.ps1')",
            @"Copy-Item -LiteralPath 'C:\Users\me\AppData\Local\Programs\Cader\install.ps1' -Destination $installer",
            $"& '{PowerShell}' '-NoProfile' '-ExecutionPolicy' 'Bypass' '-File' $installer '-SkipPrerequisites'",
            "$installed = $LASTEXITCODE",
            "Remove-Item -LiteralPath $installer -ErrorAction SilentlyContinue",
            $@"if ($installed -eq 0) {{ & '{FakeWindowsTerminal.Wt}' '-w' '0' 'new-tab' '--startingDirectory' 'C:\Users\me' 'C:\Users\me\AppData\Local\Programs\Cader\cader.exe'; exit }} else {{ Write-Host {PowerShellScript.Quote(Wording.ScriptUpdateFailedHint)} -ForegroundColor Yellow }}",
        ], customMessage: "the install replaces the folder its script sits in, so a copy runs; Cader opens in a fresh tab only when it succeeded");
    }

    [Fact]
    public void KeepAPreviewInstallOnPreviews()
    {
        TabLaunch tab = scripts.ScriptUpdate(4242, Current, Newest, FolderPath.From(@"C:\Users\me"), PowerShell, @"C:\Users\me\AppData\Local\Programs\Cader\install.ps1", prerelease: true, terminal);

        tab.Script.Split('\n')[5].ShouldBe($"& '{PowerShell}' '-NoProfile' '-ExecutionPolicy' 'Bypass' '-File' $installer '-SkipPrerequisites' '-Prerelease'");
    }

    [Fact]
    public void QuoteEveryPathInTheScriptUpdate()
    {
        TabLaunch tab = new TabScripts(Claude, @"C:\Users\O'Brien’s\AppData\Local\Programs\Cader\cader.exe", settings)
            .ScriptUpdate(4242, Current, Newest, FolderPath.From(@"C:\Users\O'Brien’s"), @"C:\Users\O'Brien’s\pwsh\pwsh.exe", @"C:\Users\O'Brien’s\AppData\Local\Programs\Cader\install.ps1", prerelease: false, terminal);

        tab.Script.ShouldContain(@"Copy-Item -LiteralPath 'C:\Users\O''Brien’’s\AppData\Local\Programs\Cader\install.ps1'");
        tab.Script.ShouldContain(@"& 'C:\Users\O''Brien’’s\pwsh\pwsh.exe' '-NoProfile'");
        tab.Script.ShouldContain(@"'--startingDirectory' 'C:\Users\O''Brien’’s' 'C:\Users\O''Brien’’s\AppData\Local\Programs\Cader\cader.exe'; exit }");
    }

    [Fact]
    public void QuoteTheOwnPathInTheUpdateTab()
    {
        TabLaunch tab = new TabScripts(Claude, @"C:\Users\O'Brien\AppData\Local\Microsoft\WinGet\Links\cader.exe", TestSettings.Current()).Update(4242, Current, Newest, FolderPath.From(@"C:\Users\O'Brien"), Winget, terminal);

        tab.Script.ShouldContain(@"'C:\Users\O''Brien\AppData\Local\Microsoft\WinGet\Links\cader.exe'; exit }");
    }

    [Fact]
    public void BuildTheTrustScript()
    {
        TabLaunch tab = scripts.Trust(Repository, TrustReturn.NewSession);

        tab.Title.ShouldBe("Trust Northwind.Orders");
        tab.StartingDirectory.ShouldBe(Repository);
        tab.Colour.ShouldBe(TabPalette.Green);
        tab.Script.Split('\n').ShouldBe([
            "Write-Host 'Cader: accept Claude Code''s trust prompt for Northwind.Orders, then exit Claude Code and press n in Cader.' -ForegroundColor Cyan",
            $"& '{Claude}'",
        ]);
    }

    [Fact]
    public void SendTheTrustTabBackToTheWizardWhenF7OpenedIt()
    {
        TabLaunch tab = scripts.Trust(Repository, TrustReturn.Wizard);

        tab.Script.Split('\n')[0].ShouldBe("Write-Host 'Cader: accept Claude Code''s trust prompt for Northwind.Orders, then exit Claude Code and press F5 in Cader''s wizard.' -ForegroundColor Cyan");
    }

    [Fact]
    public void QuoteTheFolderNameInTheTrustScript()
    {
        TabLaunch tab = scripts.Trust(FolderPath.From(@"C:\repos\Bob's tools; Remove-Item"), TrustReturn.NewSession);

        tab.Script.Split('\n')[0].ShouldBe("Write-Host 'Cader: accept Claude Code''s trust prompt for Bob''s tools; Remove-Item, then exit Claude Code and press n in Cader.' -ForegroundColor Cyan");
    }
}