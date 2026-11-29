using Source191.Cader.Application;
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

    private readonly TabScripts scripts = new(Claude, OwnExecutable);

    [Fact]
    public void BuildTheAttachScript()
    {
        Session.Background session = new(SessionId.From("sess-1"), JobId.From("81cdb0f9"), Listed.As("Refund retry policy"), Repository, Fixtures.Noon, DisplayState.Working, new JobProcess.None());
        TabRegistration registration = TabRegistration.Pending(new TabOwner.ForSession(session.SessionId), TabPalette.Default[0], Fixtures.Noon);

        TabLaunch tab = scripts.Attach(session, registration);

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
    public void BuildTheTrustScript()
    {
        TabLaunch tab = scripts.Trust(Repository);

        tab.Title.ShouldBe("Trust Northwind.Orders");
        tab.StartingDirectory.ShouldBe(Repository);
        tab.Colour.ShouldBe(TabPalette.Green);
        tab.Script.ShouldContain($"& '{Claude}'");
        tab.Script.ShouldContain("accept the trust prompt");
    }

    [Fact]
    public void BuildTheShellScript()
    {
        FolderPath worktree = FolderPath.From(@"C:\repos\Northwind.Orders-fix-123");

        TabLaunch tab = TabScripts.Shell(worktree);

        tab.ShouldBe(new TabLaunch("Northwind.Orders-fix-123", TabPalette.Last, worktree, "Clear-Host"));
    }

    [Fact]
    public void WaitUpgradeWithWingetAndRestartInTheUpdateTab()
    {
        FolderPath home = FolderPath.From(@"C:\Users\me");

        TabLaunch tab = scripts.Update(4242, home, Winget);

        tab.Title.ShouldBe("Update Cader");
        tab.StartingDirectory.ShouldBe(home);
        string[] lines = tab.Script.Split('\n');
        lines[0].ShouldBe("Wait-Process -Id '4242' -ErrorAction SilentlyContinue");
        lines[1].ShouldBe($"& '{Winget}' 'upgrade' '--id' 'Source191.Cader' '--exact' '--source' 'winget'", customMessage: "the upgrade must come from the source the check consulted, whatever other sources the machine has");
        lines[2].ShouldBe($"if ($LASTEXITCODE -eq 0) {{ & '{OwnExecutable}' }} else {{ Write-Host {PowerShellScript.Quote(Wording.WingetUpdateFailedHint)} -ForegroundColor Yellow }}");
        lines.Length.ShouldBe(3);
    }

    [Fact]
    public void UpdateAScriptInstallWithACopyOfItsInstallScript()
    {
        FolderPath home = FolderPath.From(@"C:\Users\me");
        TabScripts installed = new(Claude, @"C:\Users\me\AppData\Local\Programs\Cader\cader.exe");

        TabLaunch tab = installed.ScriptUpdate(4242, home, PowerShell, @"C:\Users\me\AppData\Local\Programs\Cader\install.ps1", prerelease: false);

        tab.Title.ShouldBe("Update Cader");
        tab.StartingDirectory.ShouldBe(home);
        tab.Colour.ShouldBe(TabPalette.Last);
        tab.Script.Split('\n').ShouldBe([
            "Wait-Process -Id '4242' -ErrorAction SilentlyContinue",
            "$installer = Join-Path ([IO.Path]::GetTempPath()) ('cader-install-' + [Guid]::NewGuid().ToString('N') + '.ps1')",
            @"Copy-Item -LiteralPath 'C:\Users\me\AppData\Local\Programs\Cader\install.ps1' -Destination $installer",
            $"& '{PowerShell}' '-NoProfile' '-ExecutionPolicy' 'Bypass' '-File' $installer '-SkipPrerequisites'",
            "$installed = $LASTEXITCODE",
            "Remove-Item -LiteralPath $installer -ErrorAction SilentlyContinue",
            $@"if ($installed -eq 0) {{ & 'C:\Users\me\AppData\Local\Programs\Cader\cader.exe' }} else {{ Write-Host {PowerShellScript.Quote(Wording.ScriptUpdateFailedHint)} -ForegroundColor Yellow }}",
        ], customMessage: "the install replaces the folder its script sits in, so a copy runs; Cader starts again only when it succeeded");
    }

    [Fact]
    public void KeepAPreviewInstallOnPreviews()
    {
        TabLaunch tab = scripts.ScriptUpdate(4242, FolderPath.From(@"C:\Users\me"), PowerShell, @"C:\Users\me\AppData\Local\Programs\Cader\install.ps1", prerelease: true);

        tab.Script.Split('\n')[3].ShouldBe($"& '{PowerShell}' '-NoProfile' '-ExecutionPolicy' 'Bypass' '-File' $installer '-SkipPrerequisites' '-Prerelease'");
    }

    [Fact]
    public void QuoteEveryPathInTheScriptUpdate()
    {
        TabLaunch tab = new TabScripts(Claude, @"C:\Users\O'Brien’s\AppData\Local\Programs\Cader\cader.exe")
            .ScriptUpdate(4242, FolderPath.From(@"C:\Users\O'Brien’s"), @"C:\Users\O'Brien’s\pwsh\pwsh.exe", @"C:\Users\O'Brien’s\AppData\Local\Programs\Cader\install.ps1", prerelease: false);

        tab.Script.ShouldContain(@"Copy-Item -LiteralPath 'C:\Users\O''Brien’’s\AppData\Local\Programs\Cader\install.ps1'");
        tab.Script.ShouldContain(@"& 'C:\Users\O''Brien’’s\pwsh\pwsh.exe' '-NoProfile'");
        tab.Script.ShouldContain(@"{ & 'C:\Users\O''Brien’’s\AppData\Local\Programs\Cader\cader.exe' }");
    }

    [Fact]
    public void QuoteTheOwnPathInTheUpdateTab()
    {
        TabLaunch tab = new TabScripts(Claude, @"C:\Users\O'Brien\AppData\Local\Microsoft\WinGet\Links\cader.exe").Update(4242, FolderPath.From(@"C:\Users\O'Brien"), Winget);

        tab.Script.ShouldContain(@"& 'C:\Users\O''Brien\AppData\Local\Microsoft\WinGet\Links\cader.exe'");
    }
    [Fact]
    public void QuoteUserTextSafely()
    {
        TabLaunch tab = scripts.Trust(FolderPath.From(@"C:\repos\Bob's tools"));

        tab.Script.Split('\n')[0].ShouldBe(
            "Write-Host 'Cader: accept the trust prompt for Bob''s tools, then exit Claude and press n in Cader to retry.' -ForegroundColor Cyan");
    }
}