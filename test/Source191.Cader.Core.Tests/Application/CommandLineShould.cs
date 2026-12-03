using Source191.Cader.Application;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.TerminalSetup;
using System.CommandLine;
using System.Text.RegularExpressions;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>
/// The command line as the user meets it: the root command invoked with in-memory writers and actions that only
/// record what reached them. Help, version and parse errors are System.CommandLine's, so these facts check what they
/// name and their exit codes, not their exact layout.
/// </summary>
public sealed class CommandLineShould : IDisposable
{
    private readonly List<string> calls = [];
    private readonly List<TerminalSetupRequest> setups = [];
    private readonly List<(HereName Name, string Prompt, string Description)> heres = [];
    private readonly StringWriter output = new();
    private readonly StringWriter error = new();

    [Fact]
    public async Task OpenTheConsoleWithNoArguments()
    {
        int exitCode = await InvokeAsync();

        exitCode.ShouldBe(0);
        calls.ShouldBe(["console"]);
    }

    [Theory]
    [InlineData(new[] { "here", "fix-tests", "-p", "Fix them" }, "here name=fix-tests prompt=Fix them")]
    [InlineData(new[] { "here" }, "here name=(folder) prompt=(none)")]
    [InlineData(new[] { "here", "fix-tests", "--prompt=Fix them" }, "here name=fix-tests prompt=Fix them")]
    [InlineData(new[] { "here", "-p:Fix them" }, "here name=(folder) prompt=Fix them")]
    [InlineData(new[] { "here", "--", "-experiment" }, "here name=-experiment prompt=(none)")]
    [InlineData(new[] { "here", "help" }, "here name=help prompt=(none)")]
    public async Task StartHereWithTheNameAndPromptGiven(string[] arguments, string call)
    {
        int exitCode = await InvokeAsync(arguments);

        exitCode.ShouldBe(0);
        calls.ShouldBe([call]);
    }

    [Fact]
    public async Task HandHereItsNameOrTheFolderName()
    {
        await InvokeAsync("here");
        await InvokeAsync("here", "fix-tests");
        await InvokeAsync("here", "");

        heres.Select(here => here.Name).ShouldBe([new HereName.FolderName(), new HereName.Typed("fix-tests"), new HereName.Typed("")], "an empty name is typed, and refused later as blank");
    }

    [Fact]
    public async Task HandHereThePromptTypedOrNothing()
    {
        await InvokeAsync("here");
        await InvokeAsync("here", "-p", "Fix them");
        await InvokeAsync("here", "-p", "");

        heres.Select(here => here.Prompt).ShouldBe(["", "Fix them", ""], "a prompt left off is empty, as the wizard's empty box is");
    }

    [Fact]
    public async Task HandHereTheDescriptionTypedOrNothing()
    {
        await InvokeAsync("here");
        await InvokeAsync("here", "fix-tests", "-d", "Flaky orders suite");
        await InvokeAsync("here", "--description=Flaky orders suite");
        await InvokeAsync("here", "-p", "Fix them", "-d", "");

        heres.Select(here => here.Description).ShouldBe(["", "Flaky orders suite", "Flaky orders suite", ""], "a description left off is empty, as the wizard's empty box is");
    }

    [Fact]
    public async Task StartADraftByItsId()
    {
        int exitCode = await InvokeAsync("start-draft", "0f8fad5bd9cb469fa16570867728950e");

        exitCode.ShouldBe(0);
        calls.ShouldBe(["draft 0f8fad5bd9cb469fa16570867728950e"]);
    }

    [Theory]
    [InlineData("--promt")]
    [InlineData("-x")]
    public async Task RefuseANameThatLooksLikeAnOption(string token)
    {
        int exitCode = await InvokeAsync("here", token);

        exitCode.ShouldBe(1);
        calls.ShouldBeEmpty();
        error.ToString().Split(Wording.NameLooksLikeAnOption(token)).Length.ShouldBe(2, "the sentence is written once");
        output.ToString().ShouldContain("--prompt");
    }

    [Fact]
    public async Task NameTheOptionLikeNameBeforeTheLibrarysOwnError()
    {
        int exitCode = await InvokeAsync("here", "-x", "x");

        exitCode.ShouldBe(1);
        calls.ShouldBeEmpty();
        error.ToString().ShouldStartWith(Wording.NameLooksLikeAnOption("-x"));
        error.ToString().Split(Wording.NameLooksLikeAnOption("-x")).Length.ShouldBe(2, "the sentence is written once");
        error.ToString().ShouldContain("'x'");
    }

    [Fact]
    public async Task TakeAPromptThatStartsWithADash()
    {
        int exitCode = await InvokeAsync("here", "fix-tests", "-p", "-fix the tests");

        exitCode.ShouldBe(0);
        calls.ShouldBe(["here name=fix-tests prompt=-fix the tests"]);
    }

    [Fact]
    public async Task SetUpTheTerminalFromItsOptions()
    {
        int exitCode = await InvokeAsync("setup-terminal", "--sound", @"C:\Windows\Media\chimes.wav", "--yes");

        exitCode.ShouldBe(0);
        setups.ShouldBe([new TerminalSetupRequest(new SoundArgument.Given(@"C:\Windows\Media\chimes.wav"), new SoundArgument.Omitted(), Yes: true, Remove: false)]);
    }

    [Theory]
    [InlineData(new[] { "setup-terminal", "--sound", "a.wav" }, "a.wav", null)]
    [InlineData(new[] { "setup-terminal", "--session-sound", "b.wav" }, null, "b.wav")]
    [InlineData(new[] { "setup-terminal", "--sound", "  ", "--session-sound", "" }, "  ", "")]
    [InlineData(new[] { "setup-terminal" }, null, null)]
    public async Task ReadSetupTerminalSoundsAsArguments(string[] arguments, string? sound, string? sessionSound)
    {
        await InvokeAsync(arguments);

        setups.Single().Sound.ShouldBe(sound is null ? new SoundArgument.Omitted() : new SoundArgument.Given(sound));
        setups.Single().SessionSound.ShouldBe(sessionSound is null ? new SoundArgument.Omitted() : new SoundArgument.Given(sessionSound), "blank text is given, and refused later by the runner");
    }

    [Fact]
    public async Task ClaimATabWithItsRegistrationAndProcess()
    {
        Guid registration = Guid.NewGuid();

        int exitCode = await InvokeAsync("claim-tab", registration.ToString("N"), "4242");

        exitCode.ShouldBe(0);
        calls.ShouldBe([$"claim {registration:N} 4242"]);
    }

    [Fact]
    public async Task PassOnTheActionsExitCode()
    {
        CommandActions actions = new(_ => Task.FromResult(0), (_, _, _, _) => Task.FromResult(2), (_, _) => Task.FromResult(0), (_, _, _) => Task.FromResult(0), (_, _) => Task.FromResult(0));

        int exitCode = await CommandLine.InvokeAsync(CommandLine.Build(actions), ["here", "a;b"], output, error);

        exitCode.ShouldBe(2);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    [InlineData("/h")]
    [InlineData("-?")]
    [InlineData("/?")]
    public async Task PrintTheHelpForEverySpelling(string flag)
    {
        int exitCode = await InvokeAsync(flag);

        exitCode.ShouldBe(0);
        calls.ShouldBeEmpty();
        output.ToString().ShouldContain("here");
        output.ToString().ShouldContain("setup-terminal");
        output.ToString().ShouldContain("Claude Code");
        output.ToString().ShouldNotContain("claim-tab");
        output.ToString().ShouldNotContain("start-draft");
    }

    [Fact]
    public async Task DescribeItselfByItsTagline()
    {
        await InvokeAsync("--help");

        output.ToString().ShouldContain("Every agent session in one tab, still there after a reboot.");
    }

    [Fact]
    public async Task SayWhereToSupportItInTheHelp()
    {
        await InvokeAsync("--help");

        output.ToString().ShouldContain(Wording.SupportLine);
    }

    [Theory]
    [InlineData("here", "--help")]
    [InlineData("here", "fix-tests", "-h")]
    public async Task PrintTheHelpOfHere(params string[] arguments)
    {
        int exitCode = await InvokeAsync(arguments);

        exitCode.ShouldBe(0);
        calls.ShouldBeEmpty();
        output.ToString().ShouldContain("--prompt");
        output.ToString().ShouldContain("--description");
        output.ToString().ShouldContain("name");
    }

    [Fact]
    public async Task SayAnEmptySessionWaitsAtItsPrompt()
    {
        await InvokeAsync("here", "--help");

        output.ToString().ShouldContain("waits at its prompt");
        output.ToString().ShouldNotContain("agent list");
    }

    [Fact]
    public async Task SayWhatTheDescriptionIsForInTheHelpOfHere()
    {
        await InvokeAsync("here", "--help");

        Collapsed(output).ShouldContain("What the session is for, shown beside it in the console.");
    }

    [Fact]
    public async Task PrintTheHelpOfSetupTerminal()
    {
        int exitCode = await InvokeAsync("setup-terminal", "-h");

        exitCode.ShouldBe(0);
        calls.ShouldBeEmpty();
        string[] options = ["--sound", "--session-sound", "--yes", "--remove"];
        foreach (string option in options)
        {
            output.ToString().ShouldContain(option);
        }
    }

    [Fact]
    public async Task PrintTheVersion()
    {
        int exitCode = await InvokeAsync("--version");

        exitCode.ShouldBe(0);
        calls.ShouldBeEmpty();
        output.ToString().ShouldNotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("frob")]
    [InlineData("--frob")]
    [InlineData("?")]
    [InlineData("-v")]
    [InlineData("help")]
    [InlineData("here", "-p", "first", "-p", "second")]
    [InlineData("here", "-d", "first", "-d", "second")]
    [InlineData("claim-tab", "not-a-guid", "4242")]
    public async Task RefuseWhatItCannotParseWithExitOne(params string[] arguments)
    {
        int exitCode = await InvokeAsync(arguments);

        exitCode.ShouldBe(1);
        calls.ShouldBeEmpty();
        error.ToString().ShouldNotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("hre", "here", new[] { "hre" })]
    [InlineData("--sund", "--sound", new[] { "setup-terminal", "--sund", @"C:\Windows\Media\chimes.wav" })]
    public async Task SuggestACloseMatch(string mistyped, string suggestion, string[] arguments)
    {
        int exitCode = await InvokeAsync(arguments);

        exitCode.ShouldBe(1);
        calls.ShouldBeEmpty();
        error.ToString().ShouldContain(mistyped);
        output.ToString().ShouldContain(suggestion);
    }

    [Fact]
    public async Task DescribeTheHereCommandAndItsNameInTheHelp()
    {
        await InvokeAsync("--help");
        string root = Collapsed(output);
        output.GetStringBuilder().Clear();
        await InvokeAsync("here", "--help");
        string here = Collapsed(output);

        root.ShouldContain("Start a supervised Claude Code session in this folder, on its current branch, and attach to it in this tab. Ctrl+Z detaches; the session keeps running.");
        here.ShouldContain("Start a supervised Claude Code session in this folder, on its current branch, and attach to it in this tab. Ctrl+Z detaches; the session keeps running.");
        here.ShouldContain("The session's name; the folder's name when left out.");
    }

    [Fact]
    public async Task DescribeSetupTerminalAndEachOfItsOptionsInTheHelp()
    {
        await InvokeAsync("setup-terminal", "--help");

        string help = Collapsed(output);
        help.ShouldContain("Add the Cader and Cader session profiles to Windows Terminal, each with a bell that sounds and flashes, offer to show again a profile Windows Terminal hides because it was deleted there, then offer to turn on Claude Code's terminal bell. Shows what it will write and asks first.");
        help.ShouldContain("--sound <wav>");
        help.ShouldContain("The bell sound of the Cader profile.");
        help.ShouldContain("--session-sound <wav>");
        help.ShouldContain("The bell sound of the Cader session profile.");
        help.ShouldContain("Write without asking.");
        help.ShouldContain("Remove the profiles, and take out of Windows Terminal's settings the entries setup added there.");
    }

    [Fact]
    public void DescribeTheHiddenClaimTabCommandForMaintainers()
    {
        Command claim = Built.Subcommands.Single(command => command.Name == "claim-tab");

        claim.Description.ShouldBe("Run by the shell inside a tab the console opened, to claim that tab.");
        claim.Hidden.ShouldBeTrue();
    }

    [Fact]
    public void DescribeTheHiddenStartDraftCommandForMaintainers()
    {
        Command draft = Built.Subcommands.Single(command => command.Name == "start-draft");

        draft.Description.ShouldBe("Run by the tab the console opened for Claude Code's trust prompt, to start the session from its draft.");
        draft.Hidden.ShouldBeTrue();
    }

    private static Command Built => CommandLine.Build(new CommandActions(_ => Task.FromResult(0), (_, _, _, _) => Task.FromResult(0), (_, _) => Task.FromResult(0), (_, _, _) => Task.FromResult(0), (_, _) => Task.FromResult(0)));

    [Fact]
    public async Task LeaveABlankLineBetweenTheRefusalAndTheHelp()
    {
        await InvokeAsync("here", "-x");

        error.ToString().ShouldBe(Wording.NameLooksLikeAnOption("-x") + Environment.NewLine + Environment.NewLine);
    }

    private static string Collapsed(StringWriter writer) => Regex.Replace(writer.ToString(), @"\s+", " ");

    private Task<int> InvokeAsync(params string[] arguments)
    {
        CommandActions actions = new(
            OpenConsole: _ => Record("console"),
            StartHere: (name, prompt, description, _) =>
            {
                heres.Add((name, prompt, description));
                return Record($"here name={Describe(name)} prompt={(prompt.Length == 0 ? "(none)" : prompt)}");
            },
            SetUpTerminal: (request, _) =>
            {
                setups.Add(request);
                return Record("setup");
            },
            ClaimTab: (registration, processId, _) => Record($"claim {registration:N} {processId}"),
            StartDraft: (draft, _) => Record($"draft {draft}"));

        return CommandLine.InvokeAsync(CommandLine.Build(actions), arguments, output, error);
    }

    private static string Describe(HereName name) => name switch
    {
        HereName.FolderName => "(folder)",
        HereName.Typed typed => typed.Text,
        _ => throw new System.Diagnostics.UnreachableException(),
    };

    private Task<int> Record(string call)
    {
        calls.Add(call);

        return Task.FromResult(0);
    }

    public void Dispose()
    {
        output.Dispose();
        error.Dispose();
    }
}