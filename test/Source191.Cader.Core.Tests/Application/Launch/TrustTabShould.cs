using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Launch;

public sealed class TrustTabShould
{
    private const string Claude = @"C:\Users\me\.local\bin\claude.exe";
    private static readonly FolderPath Billing = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing");

    private readonly FakeWindowsTerminal terminal = new();
    private readonly DiagnosticLog log = new(new FakeTimeProvider(Fixtures.Noon), []);

    private TrustTab Tab => new(terminal, new TabScripts(Claude, @"C:\Users\me\.dotnet\tools\cader.exe"), log);

    [Fact]
    public async Task OpenAClaudeCodeTabInTheFolder()
    {
        bool opened = await Tab.OpenAsync(Billing);

        opened.ShouldBeTrue();
        TabLaunch tab = terminal.Opened.ShouldHaveSingleItem();
        tab.StartingDirectory.ShouldBe(Billing);
        tab.Title.ShouldBe("Trust Northwind.Billing");
        log.Snapshot().ShouldBeEmpty();
    }

    [Fact]
    public async Task AnswerFalseAndRecordOnlyTheFailuresTypeWhenTheTabIsRefused()
    {
        terminal.FailTheOpenWith = new TerminalException(@"wt.exe refused C:\Users\me\source\repos\Northwind.Billing");

        bool opened = await Tab.OpenAsync(Billing);

        opened.ShouldBeFalse();
        DiagnosticLine.Render(log.Snapshot().ShouldHaveSingleItem()).ShouldNotContain("Northwind");
    }
}