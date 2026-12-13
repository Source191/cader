using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class OpenTrustTabHandlerShould
{
    [Fact]
    public async Task OpenAClaudeCodeTabInTheRepositoryForItsTrustPrompt()
    {
        FakeWindowsTerminal terminal = new();
        OpenTrustTabHandler handler = new(terminal, new TabScripts(@"C:\Users\me\.local\bin\claude.exe", @"C:\Users\me\.dotnet\tools\cader.exe", TestSettings.Current()));

        Outcome outcome = await handler.HandleAsync(new OpenTrustTab(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders"), TrustReturn.Wizard), CancellationToken.None);

        TabLaunch tab = terminal.Opened.ShouldHaveSingleItem();
        tab.Title.ShouldBe("Trust Northwind.Orders");
        tab.StartingDirectory.ShouldBe(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders"));
        outcome.ShouldBe(new OpenTrustTabOutcome("Northwind.Orders", TrustReturn.Wizard));
        tab.Script.ShouldContain("press F5 in Cader''s wizard");
        tab.Profile.ShouldBe(TabProfile.Skip);
    }
}