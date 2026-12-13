using Source191.Cader.Adapters.Terminal;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Text;

namespace Source191.Cader.Infrastructure.Tests;

public sealed class WindowsTerminalArgumentsShould
{
    private static readonly TabLaunch Launch = new(
        Title: "Refund retry policy",
        Colour: TabPalette.Default[1],
        StartingDirectory: FolderPath.From(@"C:\repos\Northwind.Orders"),
        Script: "& 'C:\\Users\\me\\.local\\bin\\claude.exe' attach 81cdb0f9",
        Profile: TabProfile.Run);

    private const string Pwsh = @"C:\Program Files\PowerShell\7\pwsh.exe";

    private static readonly List<string> Arguments = [.. WindowsTerminalArguments.ForTab(Launch, profile: [], Pwsh)];

    [Fact]
    public void OpenANewTabInTheCurrentWindow()
    {
        Arguments.Take(3).ShouldBe(["-w", "0", "new-tab"]);
    }

    [Fact]
    public void PassTheTitleColourAndStartingDirectoryAndSuppressTheApplicationTitle()
    {
        Arguments.ShouldContain("--title");
        Arguments[Arguments.IndexOf("--title") + 1].ShouldBe("Refund retry policy");
        Arguments[Arguments.IndexOf("--tabColor") + 1].ShouldBe("#0078D4");
        Arguments[Arguments.IndexOf("--startingDirectory") + 1].ShouldBe(@"C:\repos\Northwind.Orders");
        Arguments.ShouldContain("--suppressApplicationTitle");
    }

    [Fact]
    public void RunPowerShellWithTheEncodedScriptAndKeepTheTabOpen()
    {
        int pwsh = Arguments.IndexOf(Pwsh);

        Arguments.Skip(pwsh).Take(3).ShouldBe([Pwsh, "-NoExit", "-EncodedCommand"], customMessage: "a tab that runs the profile names no profile switch");
        string decoded = Encoding.Unicode.GetString(Convert.FromBase64String(Arguments[pwsh + 3]));
        decoded.ShouldBe(Launch.Script);
    }

    [Fact]
    public void SkipTheProfileBeforeTheScriptWhenTheTabSaysSo()
    {
        List<string> arguments = [.. WindowsTerminalArguments.ForTab(Launch with { Profile = TabProfile.Skip }, profile: [], Pwsh)];
        int pwsh = arguments.IndexOf(Pwsh);

        arguments.Skip(pwsh).Take(4).ShouldBe([Pwsh, "-NoProfile", "-NoExit", "-EncodedCommand"]);
        Encoding.Unicode.GetString(Convert.FromBase64String(arguments[^1])).ShouldBe(Launch.Script);
        Arguments.ShouldNotContain("-NoProfile");
    }

    [Fact]
    public void EscapeSemicolonsSoWindowsTerminalDoesNotSplitOnThem()
    {
        TabLaunch launch = Launch with { Title = "fix a;b", StartingDirectory = FolderPath.From(@"C:\repos\Northwind;Orders") };

        List<string> arguments = [.. WindowsTerminalArguments.ForTab(launch, profile: [], Pwsh)];

        arguments[arguments.IndexOf("--title") + 1].ShouldBe(@"fix a\;b");
        arguments[arguments.IndexOf("--startingDirectory") + 1].ShouldBe(@"C:\repos\Northwind\;Orders");
        Encoding.Unicode.GetString(Convert.FromBase64String(arguments[^1])).ShouldBe(launch.Script);
    }

    [Fact]
    public void AddTheProfileWhenGiven()
    {
        List<string> withProfile = [.. WindowsTerminalArguments.ForTab(Launch, ["--profile", "Cader session"], Pwsh)];

        withProfile[withProfile.IndexOf("--profile") + 1].ShouldBe("Cader session");
        withProfile.IndexOf("--profile").ShouldBeLessThan(withProfile.IndexOf(Pwsh));
    }

    [Fact]
    public void OmitTheProfileWhenEmpty()
    {
        Arguments.ShouldNotContain("--profile");
    }

    [Fact]
    public void BuildTheWholeArgumentListWithAndWithoutTheProfile()
    {
        string[] tail = ["--title", "Refund retry policy", "--tabColor", "#0078D4", "--suppressApplicationTitle", "--startingDirectory", @"C:\repos\Northwind.Orders", Pwsh, "-NoExit", "-EncodedCommand", EncodedCommand.Encode(Launch.Script)];

        Arguments.ShouldBe(["-w", "0", "new-tab", .. tail]);
        WindowsTerminalArguments.ForTab(Launch, ["--profile", "Cader session"], Pwsh).ShouldBe(["-w", "0", "new-tab", "--profile", "Cader session", .. tail]);
    }

    [Fact]
    public void NamePwshByItsFullPath()
    {
        TabLaunch launch = Launch with { StartingDirectory = FolderPath.From(@"C:\repos\Northwind;Orders") };
        List<string> arguments = [.. WindowsTerminalArguments.ForTab(launch, profile: [], Pwsh)];

        arguments[arguments.IndexOf("--startingDirectory") + 2].ShouldBe(@"C:\Program Files\PowerShell\7\pwsh.exe");
        arguments[arguments.IndexOf("--startingDirectory") + 1].ShouldBe(@"C:\repos\Northwind\;Orders");
    }

    [Fact]
    public void OpenTheConsoleInTheCaderProfile()
    {
        WindowsTerminalArguments.ForConsoleProfileTab(FolderPath.From(@"C:\Users\me")).ShouldBe(["-w", "0", "new-tab", "--profile", "Cader", "--startingDirectory", @"C:\Users\me"]);
    }

    [Fact]
    public void OpenTheConsoleByItsPathWithoutAProfile()
    {
        IReadOnlyList<string> arguments = WindowsTerminalArguments.ForConsoleTab(@"C:\Users\me\AppData\Local\Programs\Cader\cader.exe", FolderPath.From(@"C:\Users\me"));

        arguments.ShouldBe(["-w", "0", "new-tab", "--startingDirectory", @"C:\Users\me", @"C:\Users\me\AppData\Local\Programs\Cader\cader.exe"]);
        arguments.ShouldNotContain("--title", customMessage: "a fixed title, colour or suppressed application title would block the console's own");
        arguments.ShouldNotContain("--tabColor");
        arguments.ShouldNotContain("--suppressApplicationTitle");
    }

    [Fact]
    public void EscapeSemicolonsInTheConsoleTab()
    {
        FolderPath home = FolderPath.From(@"C:\Users\me;too");

        WindowsTerminalArguments.ForConsoleTab(@"C:\Tools;Cader\cader.exe", home).ShouldBe(["-w", "0", "new-tab", "--startingDirectory", @"C:\Users\me\;too", @"C:\Tools\;Cader\cader.exe"]);
        WindowsTerminalArguments.ForConsoleProfileTab(home)[^1].ShouldBe(@"C:\Users\me\;too");
    }

    [Fact]
    public void PutTheTabOptionsBeforeTheCommand()
    {
        Arguments.IndexOf("--suppressApplicationTitle").ShouldBeLessThan(Arguments.IndexOf(Pwsh));
    }
}