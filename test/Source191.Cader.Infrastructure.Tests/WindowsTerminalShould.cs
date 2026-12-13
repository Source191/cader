using Source191.Cader.Adapters.Terminal;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Infrastructure.Tests;

public sealed class WindowsTerminalShould
{
    private const string Wt = @"C:\Users\me\AppData\Local\Microsoft\WindowsApps\wt.exe";
    private const string Pwsh = @"C:\Program Files\PowerShell\7\pwsh.exe";
    private const string ConsoleExecutable = @"C:\Users\me\AppData\Local\Programs\Cader\cader.exe";
    private static readonly FolderPath Home = FolderPath.From(@"C:\Users\me");

    private static readonly TabLaunch Launch = new("Title", TabPalette.Default[0], FolderPath.From(@"C:\repos\Northwind.Orders"), "Write-Host hi", TabProfile.Run);

    [Fact]
    public async Task OpenATabByRunningWtWithTheBuiltArguments()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
        WindowsTerminal terminal = new(processes, new FakeTerminalFragment(), new ProgramLocation.Found(Wt), new ProgramLocation.Found(Pwsh));

        await terminal.OpenTabAsync(Launch, CancellationToken.None);

        ProcessRequest request = processes.CapturedRequests.Single();
        request.FileName.ShouldBe(Wt);
        request.Arguments.ShouldBe(WindowsTerminalArguments.ForTab(Launch, profile: [], Pwsh));
    }

    [Fact]
    public async Task OpenTabsInTheSessionProfileWhenTheFragmentExists()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
        WindowsTerminal terminal = new(processes, new FakeTerminalFragment().Installed(), new ProgramLocation.Found(Wt), new ProgramLocation.Found(Pwsh));

        await terminal.OpenTabAsync(Launch, CancellationToken.None);

        processes.CapturedRequests.Single().Arguments.ShouldBe(WindowsTerminalArguments.ForTab(Launch, ["--profile", "Cader session"], Pwsh));
    }

    [Fact]
    public async Task OpenTabsInTheDefaultProfileOtherwise()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
        WindowsTerminal terminal = new(processes, new FakeTerminalFragment(), new ProgramLocation.Found(Wt), new ProgramLocation.Found(Pwsh));

        await terminal.OpenTabAsync(Launch, CancellationToken.None);

        processes.CapturedRequests.Single().Arguments.ShouldNotContain("--profile");
    }

    [Fact]
    public void AnswerTheConsoleTabInTheCaderProfileWhenItStartsThisCopy()
    {
        WindowsTerminal terminal = new(new FakeProcessRunner(), new FakeTerminalFragment().Starting(ConsoleExecutable.ToUpperInvariant()), new ProgramLocation.Found(Wt), new ProgramLocation.Found(Pwsh));

        WindowsTerminalCall call = terminal.ConsoleTab(ConsoleExecutable, Home);

        call.Executable.ShouldBe(Wt);
        call.Arguments.ShouldBe(WindowsTerminalArguments.ForConsoleProfileTab(Home));
    }

    [Fact]
    public void AnswerAPlainConsoleTabWhenTheProfileStartsAnotherCopy()
    {
        WindowsTerminal terminal = new(new FakeProcessRunner(), new FakeTerminalFragment().Starting(@"C:\Users\me\AppData\Local\Microsoft\WinGet\Links\cader.exe"), new ProgramLocation.Found(Wt), new ProgramLocation.Found(Pwsh));

        terminal.ConsoleTab(ConsoleExecutable, Home).Arguments.ShouldBe(WindowsTerminalArguments.ForConsoleTab(ConsoleExecutable, Home));
    }

    [Fact]
    public void AnswerAPlainConsoleTabWhenTheProfilesProgramIsNotKnown()
    {
        WindowsTerminal terminal = new(new FakeProcessRunner(), new FakeTerminalFragment().Installed(), new ProgramLocation.Found(Wt), new ProgramLocation.Found(Pwsh));

        terminal.ConsoleTab(ConsoleExecutable, Home).Arguments.ShouldBe(WindowsTerminalArguments.ForConsoleTab(ConsoleExecutable, Home));
    }

    [Fact]
    public void AnswerAPlainConsoleTabOtherwise()
    {
        WindowsTerminal terminal = new(new FakeProcessRunner(), new FakeTerminalFragment(), new ProgramLocation.Found(Wt), new ProgramLocation.Found(Pwsh));

        WindowsTerminalCall call = terminal.ConsoleTab(ConsoleExecutable, Home);

        call.Executable.ShouldBe(Wt);
        call.Arguments.ShouldBe(WindowsTerminalArguments.ForConsoleTab(ConsoleExecutable, Home));
    }

    [Fact]
    public void RefuseAConsoleTabWithoutWt()
    {
        WindowsTerminal terminal = new(new FakeProcessRunner(), new FakeTerminalFragment(), new ProgramLocation.Missing(), new ProgramLocation.Found(Pwsh));

        Should.Throw<TerminalException>(() => terminal.ConsoleTab(ConsoleExecutable, Home)).Message.ShouldBe("Windows Terminal (wt.exe) was not found on the PATH, so no tab can be opened.");
    }

    [Fact]
    public async Task ThrowWhenWindowsTerminalRefusesTheTab()
    {
        FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(1, string.Empty, "bad args"));
        WindowsTerminal terminal = new(processes, new FakeTerminalFragment(), new ProgramLocation.Found(Wt), new ProgramLocation.Found(Pwsh));

        TerminalException exception = await Should.ThrowAsync<TerminalException>(() => terminal.OpenTabAsync(Launch, CancellationToken.None));

        exception.Message.ShouldContain("bad args");
    }

    [Fact]
    public async Task RefuseToOpenATabWithoutWt()
    {
        FakeProcessRunner processes = new();
        WindowsTerminal terminal = new(processes, new FakeTerminalFragment(), new ProgramLocation.Missing(), new ProgramLocation.Found(Pwsh));

        TerminalException exception = await Should.ThrowAsync<TerminalException>(() => terminal.OpenTabAsync(Launch, CancellationToken.None));

        exception.Message.ShouldBe("Windows Terminal (wt.exe) was not found on the PATH, so no tab can be opened.");
        processes.CapturedRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task ThrowNamingPwshWhenItIsNotOnThePath()
    {
        FakeProcessRunner processes = new();
        WindowsTerminal terminal = new(processes, new FakeTerminalFragment(), new ProgramLocation.Found(Wt), new ProgramLocation.Missing());

        TerminalException exception = await Should.ThrowAsync<TerminalException>(() => terminal.OpenTabAsync(Launch, CancellationToken.None));

        exception.Message.ShouldBe("PowerShell 7 (pwsh.exe) was not found on the PATH, so no tab can be opened.");
        processes.CapturedRequests.ShouldBeEmpty();
    }
}