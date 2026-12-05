using Source191.Cader.Application;
using Source191.Cader.Application.TerminalSetup;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.TerminalSetup;

public sealed class TerminalSetupRunnerShould : IDisposable
{
    private const string OwnExecutable = @"C:\Users\me\.dotnet\tools\cader.exe";
    private const string Media = @"C:\Windows\Media";
    private const string NotifyMessaging = @"C:\Windows\Media\Windows Notify Messaging.wav";
    private const string ProximityNotification = @"C:\Windows\Media\Windows Proximity Notification.wav";
    private const string Chimes = @"C:\Windows\Media\chimes.wav";

    private readonly FakeFolders folders = new FakeFolders().WithFile(NotifyMessaging).WithFile(ProximityNotification).WithFile(Chimes).WithFile(@"C:\Windows\Media\notes.txt");
    private readonly FakeTerminalFragment fragment = new();
    private readonly FakeClaudeSettings settings = new();
    private FakeTerminalSettings terminal = new();
    private readonly StringWriter output = new();
    private readonly StringWriter error = new();

    private static readonly TerminalSetupRequest Defaults = new(new SoundArgument.Omitted(), new SoundArgument.Omitted(), Yes: false, Remove: false);

    [Fact]
    public async Task ShowTheFragmentAndProfilesAndWriteNothingWhenDeclined()
    {
        int exitCode = await RunAsync("n\nn\n");

        exitCode.ShouldBe(0);
        fragment.Written.ShouldBeEmpty();
        settings.Enabled.ShouldBe(0);
        output.ToString().ShouldContain(Wording.TerminalSetupPlan(fragment.Location, DefaultProfiles, terminalHidesAProfile: false));
        output.ToString().ShouldContain(Wording.WriteProfilesQuestion);
        output.ToString().ShouldContain(Wording.NothingWritten);
    }

    [Fact]
    public async Task WriteNothingAtTheEndOfInput()
    {
        int exitCode = await RunAsync(string.Empty);

        exitCode.ShouldBe(0);
        fragment.Written.ShouldBeEmpty();
        settings.Enabled.ShouldBe(0);
        output.ToString().ShouldContain(Wording.NothingWritten);
    }

    [Fact]
    public async Task WriteTheProfilesWithDefaultSoundsAndSayToRestart()
    {
        int exitCode = await RunAsync("y\nn\n");

        exitCode.ShouldBe(0);
        fragment.Written.ShouldBe([new TerminalProfiles(OwnExecutable, new BellSound.File(NotifyMessaging), new BellSound.File(ProximityNotification))]);
        output.ToString().ShouldContain(Wording.ProfilesWritten(fragment.Location));
        output.ToString().ShouldNotContain(Wording.NothingWritten);
    }

    [Fact]
    public async Task AcceptAYesAnswerInAnyCase()
    {
        await RunAsync(" YES \nn\n");

        fragment.Written.Count.ShouldBe(1);
    }

    [Fact]
    public async Task WriteGivenSounds()
    {
        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true, Sound = new SoundArgument.Given(Chimes), SessionSound = new SoundArgument.Given(NotifyMessaging.ToUpperInvariant()) });

        exitCode.ShouldBe(0);
        fragment.Written.Single().ShouldBe(new TerminalProfiles(OwnExecutable, new BellSound.File(Chimes), new BellSound.File(NotifyMessaging.ToUpperInvariant())));
    }

    [Fact]
    public async Task WriteARelativeSoundAsAFullPathBecauseWindowsTerminalWillNotShareOurFolder()
    {
        string full = Path.GetFullPath("ding.wav");
        folders.WithFile(full);

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true, Sound = new SoundArgument.Given("ding.wav") });

        exitCode.ShouldBe(0);
        fragment.Written.Single().ConsoleSound.ShouldBe(new BellSound.File(full));
    }

    [Fact]
    public async Task NameTheValueItReplacesWhenClaudeUsesAnotherChannel()
    {
        FakeClaudeSettings other = new(new NotificationChannelState.Configured("iterm2"));
        TerminalSetupRunner runner = new(folders, fragment, terminal, other, OwnExecutable, Media, new StringReader("n\nn\n"), output, error);

        await runner.RunAsync(Defaults, CancellationToken.None);

        output.ToString().ShouldContain(Wording.ClaudeBellPlan(other.Location, replacing: "iterm2"));
    }

    [Fact]
    public async Task ReturnOneWhenTheFragmentCannotBeRemoved()
    {
        fragment.Installed();
        fragment.FailTheRemovalWith = new IOException("in use");

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSetupFailed(fragment.Location, "in use"));
    }

    [Fact]
    public async Task ReturnOneWhenAccessToTheFragmentIsDenied()
    {
        fragment.Installed();
        fragment.FailTheRemovalWith = new UnauthorizedAccessException("Access to the path is denied.");

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSetupFailed(fragment.Location, "Access to the path is denied."));
    }

    [Fact]
    public async Task LeaveOutAMissingDefaultAndSaySo()
    {
        FakeFolders withoutDefault = new FakeFolders().WithFile(ProximityNotification);
        TerminalSetupRunner runner = new(withoutDefault, fragment, terminal, settings, OwnExecutable, Media, new StringReader("y\nn\n"), output, error);

        await runner.RunAsync(Defaults, CancellationToken.None);

        fragment.Written.Single().ShouldBe(new TerminalProfiles(OwnExecutable, new BellSound.TerminalDefault(), new BellSound.File(ProximityNotification)));
        output.ToString().ShouldContain(Wording.DefaultSoundMissing("Cader", NotifyMessaging));
        output.ToString().ShouldNotContain("Cader session profile uses");
    }

    [Fact]
    public async Task RefuseAMissingSoundWithExitTwo()
    {
        int exitCode = await RunAsync("y\ny\n", Defaults with { Sound = new SoundArgument.Given(@"C:\Users\me\missing.wav") });

        exitCode.ShouldBe(2);
        error.ToString().ShouldContain(Wording.DescribeSetupProblem(new TerminalSetupProblem.SoundNotFound(@"C:\Users\me\missing.wav")));
        output.ToString().ShouldBeEmpty();
        fragment.Written.ShouldBeEmpty();
        settings.Enabled.ShouldBe(0);
    }

    [Fact]
    public async Task RefuseASoundThatIsNotAWavFileWithExitTwo()
    {
        int exitCode = await RunAsync("y\ny\n", Defaults with { SessionSound = new SoundArgument.Given(@"C:\Windows\Media\notes.txt") });

        exitCode.ShouldBe(2);
        error.ToString().ShouldContain(Wording.DescribeSetupProblem(new TerminalSetupProblem.SoundNotWav(@"C:\Windows\Media\notes.txt")));
        fragment.Written.ShouldBeEmpty();
    }

    [Fact]
    public async Task RefuseABlankSoundAsMissingWithExitTwo()
    {
        int exitCode = await RunAsync("y\ny\n", Defaults with { Sound = new SoundArgument.Given("  ") });

        exitCode.ShouldBe(2);
        error.ToString().ShouldBe(Wording.DescribeSetupProblem(new TerminalSetupProblem.SoundNotFound("  ")) + Environment.NewLine, "blank text is kept as it is, never made a full path");
        fragment.Written.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReportTheConsoleSoundsProblemBeforeTheSessionSounds()
    {
        int exitCode = await RunAsync("y\ny\n", Defaults with { Sound = new SoundArgument.Given(@"C:\Windows\Media\notes.txt"), SessionSound = new SoundArgument.Given(@"C:\Users\me\missing.wav") });

        exitCode.ShouldBe(2);
        error.ToString().ShouldBe(Wording.DescribeSetupProblem(new TerminalSetupProblem.SoundNotWav(@"C:\Windows\Media\notes.txt")) + Environment.NewLine, "the first refusal wins");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task RefuseRemoveWithEitherSoundWithExitTwo(bool sound, bool sessionSound)
    {
        SoundArgument chimes = new SoundArgument.Given(Chimes);

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Sound = sound ? chimes : new SoundArgument.Omitted(), SessionSound = sessionSound ? chimes : new SoundArgument.Omitted() });

        exitCode.ShouldBe(2);
        error.ToString().ShouldBe(Wording.DescribeSetupProblem(new TerminalSetupProblem.RemoveWithSound()) + Environment.NewLine);
        fragment.Removals.ShouldBe(0);
        fragment.Written.ShouldBeEmpty();
    }

    public static TheoryData<NotificationChannelState, string?> ChannelsNotTheBell => new()
    {
        { new NotificationChannelState.Missing(), null },
        { new NotificationChannelState.Unset(), null },
        { new NotificationChannelState.Configured("claude_default"), "claude_default" },
    };

    [Theory]
    [MemberData(nameof(ChannelsNotTheBell))]
    public async Task OfferTheTerminalBellWhenItIsNotAlreadySet(NotificationChannelState state, string? current)
    {
        FakeClaudeSettings other = new(state);
        TerminalSetupRunner runner = new(folders, fragment, terminal, other, OwnExecutable, Media, new StringReader("n\nn\n"), output, error);

        await runner.RunAsync(Defaults, CancellationToken.None);

        output.ToString().ShouldContain(Wording.ClaudeBellPlan(other.Location, current));
        output.ToString().ShouldContain(Wording.TurnOnClaudeBellQuestion);
    }

    [Fact]
    public async Task NameTheSettingsFileOfTheClaudeFolderItWasGiven()
    {
        FakeClaudeSettings personal = new() { Location = @"C:\Users\me\.claude-personal\settings.json" };
        TerminalSetupRunner runner = new(folders, fragment, terminal, personal, OwnExecutable, Media, new StringReader("n\nn\n"), output, error);

        await runner.RunAsync(Defaults, CancellationToken.None);

        output.ToString().ShouldContain(@"C:\Users\me\.claude-personal\settings.json");
        output.ToString().ShouldNotContain(@"C:\Users\me\.claude\settings.json");
    }

    [Fact]
    public async Task NotOfferTheTerminalBellWhenItIsAlreadyOn()
    {
        FakeClaudeSettings alreadyOn = new(new NotificationChannelState.Configured(NotificationChannelState.TerminalBell));
        TerminalSetupRunner runner = new(folders, fragment, terminal, alreadyOn, OwnExecutable, Media, new StringReader("y\n"), output, error);

        await runner.RunAsync(Defaults, CancellationToken.None);

        output.ToString().ShouldContain(Wording.ClaudeBellAlreadyOn);
        output.ToString().ShouldNotContain(Wording.TurnOnClaudeBellQuestion);
        alreadyOn.Enabled.ShouldBe(0);
    }

    [Fact]
    public async Task EnableTheTerminalBellWhenAccepted()
    {
        int exitCode = await RunAsync("n\ny\n");

        exitCode.ShouldBe(0);
        settings.Enabled.ShouldBe(1);
        fragment.Written.ShouldBeEmpty();
        output.ToString().ShouldContain(Wording.ClaudeBellEnabled(settings.Location));
        output.ToString().ShouldNotContain(Wording.NothingWritten);
    }

    [Fact]
    public async Task SkipAnUnreadableSettingsFileButStillWriteProfiles()
    {
        FakeClaudeSettings unreadable = new(new NotificationChannelState.Unreadable("bad json"));
        TerminalSetupRunner runner = new(folders, fragment, terminal, unreadable, OwnExecutable, Media, new StringReader("y\n"), output, error);

        int exitCode = await runner.RunAsync(Defaults, CancellationToken.None);

        exitCode.ShouldBe(0);
        fragment.Written.Count.ShouldBe(1);
        unreadable.Enabled.ShouldBe(0);
        output.ToString().ShouldContain(Wording.ClaudeSettingsUnreadable(unreadable.Location, "bad json"));
    }

    [Fact]
    public async Task AnswerBothQuestionsWithYes()
    {
        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(0);
        fragment.Written.Count.ShouldBe(1);
        settings.Enabled.ShouldBe(1);
        output.ToString().ShouldNotContain(Wording.WriteProfilesQuestion);
        output.ToString().ShouldNotContain(Wording.TurnOnClaudeBellQuestion);
    }

    [Fact]
    public async Task RemoveTheFragmentAndLeaveClaudeSettingsAlone()
    {
        fragment.Installed();

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true });

        exitCode.ShouldBe(0);
        fragment.Exists.ShouldBeFalse();
        settings.Enabled.ShouldBe(0);
        output.ToString().ShouldContain(Wording.ProfilesRemoved(fragment.Location));
    }

    [Fact]
    public async Task ReportNothingToRemove()
    {
        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(0);
        output.ToString().ShouldContain(Wording.NothingToRemove);
    }

    [Fact]
    public async Task ReportNothingToRemoveWhenTerminalsSettingsHoldNoEntrySetupAdded()
    {
        terminal = Adding();

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(0);
        output.ToString().ShouldContain(Wording.NothingToRemove);
        output.ToString().ShouldNotContain(Wording.NothingWritten);
    }

    [Fact]
    public async Task ReturnOneWhenTheFragmentCannotBeWritten()
    {
        fragment.FailTheWriteWith = new IOException("disk full");

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSetupFailed(fragment.Location, "disk full"));
        settings.Enabled.ShouldBe(0);
    }

    [Fact]
    public async Task ReturnOneWhenClaudeSettingsCannotBeWritten()
    {
        settings.FailTheWriteWith = new IOException("locked");

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSetupFailed(settings.Location, "locked"));
    }

    [Fact]
    public async Task TouchNothingButTheFragmentAndThePreferredNotificationChannel()
    {
        await RunAsync(string.Empty, Defaults with { Yes = true });

        fragment.Written.Count.ShouldBe(1);
        fragment.Removals.ShouldBe(0);
        settings.Enabled.ShouldBe(1);
        settings.State.ShouldBe(new NotificationChannelState.Configured(NotificationChannelState.TerminalBell));
    }

    [Fact]
    public async Task ShowAgainAProfileWindowsTerminalHidesWhenAccepted()
    {
        fragment.Installed();
        terminal = Hiding(SessionEntry);

        int exitCode = await RunAsync("y\ny\ny\n");

        exitCode.ShouldBe(0);
        terminal.Added.ShouldBe([[SessionEntry]]);
        output.ToString().ShouldContain(Wording.HiddenProfilesPlan(terminal.Location, [SessionEntry]));
        output.ToString().ShouldContain(Wording.ShowHiddenProfilesQuestion);
        output.ToString().ShouldContain(Wording.HiddenProfilesShown(terminal.Location, terminal.Backup));
        settings.Enabled.ShouldBe(1);
    }

    [Fact]
    public async Task AddNothingToTerminalsSettingsWhenDeclined()
    {
        fragment.Installed();
        terminal = Hiding(SessionEntry);

        int exitCode = await RunAsync("y\nn\nn\n");

        exitCode.ShouldBe(0);
        terminal.Added.ShouldBeEmpty();
        output.ToString().ShouldNotContain(Wording.HiddenProfilesShown(terminal.Location, terminal.Backup));
    }

    [Fact]
    public async Task AddBothEntriesWithoutAskingWhenToldYes()
    {
        terminal = Hiding(CaderEntry, SessionEntry);

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(0);
        terminal.Added.ShouldBe([[CaderEntry, SessionEntry]]);
        output.ToString().ShouldNotContain(Wording.ShowHiddenProfilesQuestion);
    }

    [Fact]
    public async Task SayTerminalsSettingsAreNotChangedAndAskNothingOfThemWhenNothingIsHidden()
    {
        fragment.Installed();
        terminal = new FakeTerminalSettings(new TerminalProfileRecords.Read(new HashSet<TerminalProfileId>([CaderEntry.Id]), new HashSet<TerminalProfileId>([CaderEntry.Id]), new HashSet<TerminalProfileId>()));

        await RunAsync("y\ny\n");

        output.ToString().ShouldContain(Wording.TerminalSetupPlan(fragment.Location, DefaultProfiles, terminalHidesAProfile: false));
        output.ToString().ShouldContain("Your Windows Terminal settings file is not changed.");
        output.ToString().ShouldNotContain(Wording.ShowHiddenProfilesQuestion);
        terminal.Added.ShouldBeEmpty();
    }

    [Fact]
    public async Task LeaveOutThatTerminalsSettingsAreNotChangedWhenAProfileIsHidden()
    {
        terminal = Hiding(CaderEntry);

        await RunAsync("n\nn\n");

        output.ToString().ShouldContain(Wording.TerminalSetupPlan(fragment.Location, DefaultProfiles, terminalHidesAProfile: true));
        output.ToString().ShouldNotContain("Your Windows Terminal settings file is not changed.");
    }

    [Fact]
    public async Task SayNothingWasWrittenOnlyWhenEveryStepWasSkipped()
    {
        terminal = Hiding(SessionEntry);

        await RunAsync("n\nn\n");

        output.ToString().ShouldContain(Wording.NothingWritten);
    }

    [Fact]
    public async Task NotSayNothingWasWrittenWhenOnlyTheHiddenProfilesWereShown()
    {
        fragment.Installed();
        terminal = Hiding(SessionEntry);

        await RunAsync("n\ny\nn\n");

        terminal.Added.ShouldBe([[SessionEntry]]);
        fragment.Written.ShouldBeEmpty();
        output.ToString().ShouldNotContain(Wording.NothingWritten);
    }

    [Fact]
    public async Task SayTerminalsUnreadableSettingsWereLeftAloneAndCarryOn()
    {
        terminal = new FakeTerminalSettings(new TerminalProfileRecords.Unreadable("bad json"));

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(0);
        output.ToString().ShouldContain(Wording.TerminalSettingsUnreadable(terminal.Location, "bad json"));
        terminal.Added.ShouldBeEmpty();
        fragment.Written.Count.ShouldBe(1);
        settings.Enabled.ShouldBe(1);
    }

    [Fact]
    public async Task SayNothingOfTerminalsSettingsWhenTheyAreMissing()
    {
        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(0);
        output.ToString().ShouldNotContain(terminal.Location);
        terminal.Added.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReportNothingHiddenWhenTheFragmentIsDeclined()
    {
        terminal = Hiding(SessionEntry);

        int exitCode = await RunAsync("n\nn\n");

        exitCode.ShouldBe(0);
        output.ToString().ShouldNotContain(Wording.HiddenProfilesPlan(terminal.Location, [SessionEntry]));
        terminal.Added.ShouldBeEmpty();
    }

    [Fact]
    public async Task SkipEverythingAfterAFailedFragmentWrite()
    {
        fragment.Installed();
        fragment.FailTheWriteWith = new IOException("disk full");
        terminal = Hiding(SessionEntry);

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(1);
        terminal.Added.ShouldBeEmpty();
        settings.Enabled.ShouldBe(0);
    }

    [Fact]
    public async Task ReportAFailedEntryWriteAndStillOfferTheBell()
    {
        terminal = Hiding(SessionEntry);
        terminal.FailTheWriteWith = new IOException("in use");

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSetupFailed(terminal.Location, "in use"));
        fragment.Written.Count.ShouldBe(1);
        settings.Enabled.ShouldBe(1);
    }

    [Fact]
    public async Task GiveTheEntriesToAddByHandWhenTerminalsSettingsFileIsALink()
    {
        terminal = Hiding(SessionEntry);
        terminal.Answer = new TerminalSettingsEdit.IsALink();

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSettingsLinked(terminal.Location, [SessionEntry]));
        output.ToString().ShouldNotContain(Wording.HiddenProfilesShown(terminal.Location, terminal.Backup));
        fragment.Written.Count.ShouldBe(1);
        settings.Enabled.ShouldBe(1);
    }

    [Fact]
    public async Task ReportThatTerminalsSettingsChangedMeanwhileAndStillOfferTheBell()
    {
        terminal = Hiding(SessionEntry);
        terminal.Answer = new TerminalSettingsEdit.ChangedMeanwhile();

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSettingsChanged(terminal.Location));
        terminal.Added.ShouldBeEmpty();
        fragment.Written.Count.ShouldBe(1);
        settings.Enabled.ShouldBe(1);
    }

    [Fact]
    public async Task GiveTheEntriesToAddByHandWhenTerminalsSettingsFileIsReadOnly()
    {
        terminal = Hiding(SessionEntry);
        terminal.Answer = new TerminalSettingsEdit.IsReadOnly();

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSettingsReadOnly(terminal.Location, [SessionEntry]));
        terminal.Added.ShouldBeEmpty();
        fragment.Written.Count.ShouldBe(1);
        settings.Enabled.ShouldBe(1);
    }

    [Fact]
    public async Task ReportThatTerminalsNewSettingsDidNotCheckOutAndStillOfferTheBell()
    {
        terminal = Hiding(SessionEntry);
        terminal.Answer = new TerminalSettingsEdit.NotVerified();

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSettingsNotVerified(terminal.Location));
        terminal.Added.ShouldBeEmpty();
        fragment.Written.Count.ShouldBe(1);
        settings.Enabled.ShouldBe(1);
    }

    [Fact]
    public async Task SayNothingWhenAWriteFindsNothingToAdd()
    {
        terminal = Hiding(SessionEntry);
        terminal.Answer = new TerminalSettingsEdit.Unchanged();

        int exitCode = await RunAsync(string.Empty, Defaults with { Yes = true });

        exitCode.ShouldBe(0);
        error.ToString().ShouldBeEmpty();
        output.ToString().ShouldNotContain(Wording.HiddenProfilesShown(terminal.Location, terminal.Backup));
    }

    [Fact]
    public async Task ShowTheEntriesSetupAddedAndTakeThemOutOnceAgreed()
    {
        fragment.Installed();
        terminal = Adding(CaderEntry, SessionEntry);

        int exitCode = await RunAsync("y\n", Defaults with { Remove = true });

        exitCode.ShouldBe(0);
        fragment.Exists.ShouldBeFalse();
        terminal.Removed.ShouldBe([[CaderEntry, SessionEntry]]);
        output.ToString().ShouldContain(Wording.ProfilesRemoved(fragment.Location));
        output.ToString().ShouldContain(Wording.EntriesToRemovePlan(terminal.Location, [CaderEntry, SessionEntry]));
        output.ToString().ShouldContain(Wording.RemoveEntriesQuestion);
        output.ToString().ShouldContain(Wording.EntriesRemoved(terminal.Location, terminal.Backup));
        output.ToString().ShouldNotContain(Wording.NothingToRemove);
        settings.Enabled.ShouldBe(0);
    }

    [Fact]
    public async Task TakeTheEntriesOutWithoutAskingGivenYes()
    {
        terminal = Adding(SessionEntry);

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(0);
        terminal.Removed.ShouldBe([[SessionEntry]]);
        output.ToString().ShouldNotContain(Wording.RemoveEntriesQuestion);
        output.ToString().ShouldContain(Wording.EntriesRemoved(terminal.Location, terminal.Backup));
        output.ToString().ShouldNotContain(Wording.NothingToRemove);
    }

    [Fact]
    public async Task LeaveTheEntriesWhenDeclinedAndSayNothingWasWritten()
    {
        terminal = Adding(SessionEntry);

        int exitCode = await RunAsync("n\n", Defaults with { Remove = true });

        exitCode.ShouldBe(0);
        terminal.Removed.ShouldBeEmpty();
        output.ToString().ShouldContain(Wording.NothingWritten);
        output.ToString().ShouldNotContain(Wording.NothingToRemove);
    }

    [Fact]
    public async Task RemoveTheFragmentAndLeaveTerminalsSettingsAloneWhenSetupAddedNothing()
    {
        fragment.Installed();
        terminal = Adding();

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true });

        exitCode.ShouldBe(0);
        terminal.Removed.ShouldBeEmpty();
        output.ToString().ShouldContain(Wording.ProfilesRemoved(fragment.Location));
        output.ToString().ShouldNotContain(Wording.RemoveEntriesQuestion);
        output.ToString().ShouldNotContain(Wording.NothingToRemove);
    }

    [Fact]
    public async Task ReportUnreadableTerminalSettingsWhenRemovingAndLeaveThemAlone()
    {
        fragment.Installed();
        terminal = new FakeTerminalSettings(new TerminalProfileRecords.Unreadable("bad json"));

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(0);
        fragment.Exists.ShouldBeFalse();
        terminal.Removed.ShouldBeEmpty();
        output.ToString().ShouldContain(Wording.TerminalSettingsUnreadable(terminal.Location, "bad json"));
    }

    [Fact]
    public async Task SayNothingWasWrittenWhenTerminalsSettingsAreUnreadableAndThereIsNoFragment()
    {
        terminal = new FakeTerminalSettings(new TerminalProfileRecords.Unreadable("bad json"));

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true });

        exitCode.ShouldBe(0);
        output.ToString().ShouldContain(Wording.NothingWritten);
        output.ToString().ShouldNotContain(Wording.NothingToRemove);
    }

    [Fact]
    public async Task LeaveTheEntriesWhenTheFragmentCannotBeRemoved()
    {
        fragment.Installed();
        fragment.FailTheRemovalWith = new IOException("in use");
        terminal = Adding(SessionEntry);

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(1);
        terminal.Removed.ShouldBeEmpty();
    }

    [Fact]
    public async Task GiveTheEntriesToTakeOutByHandWhenTerminalsSettingsFileIsALink()
    {
        terminal = Adding(SessionEntry);
        terminal.Answer = new TerminalSettingsEdit.IsALink();

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSettingsLinkedForRemoval(terminal.Location, [SessionEntry]));
    }

    [Fact]
    public async Task GiveTheEntriesToTakeOutByHandWhenTerminalsSettingsFileIsReadOnly()
    {
        terminal = Adding(SessionEntry);
        terminal.Answer = new TerminalSettingsEdit.IsReadOnly();

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSettingsReadOnlyForRemoval(terminal.Location, [SessionEntry]));
    }

    [Fact]
    public async Task ReportThatTerminalsSettingsChangedWhileTheEntriesWereTakenOut()
    {
        terminal = Adding(SessionEntry);
        terminal.Answer = new TerminalSettingsEdit.ChangedMeanwhile();

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSettingsChanged(terminal.Location));
    }

    [Fact]
    public async Task ReportThatTerminalsSettingsWithoutTheEntriesDidNotCheckOut()
    {
        terminal = Adding(SessionEntry);
        terminal.Answer = new TerminalSettingsEdit.NotVerified();

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSettingsNotVerified(terminal.Location));
    }

    [Fact]
    public async Task SayNothingWasWrittenWhenTheEntriesHaveGoneByTheTimeOfTheWrite()
    {
        terminal = Adding(SessionEntry);
        terminal.Answer = new TerminalSettingsEdit.Unchanged();

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(0);
        output.ToString().ShouldContain(Wording.NothingWritten);
        output.ToString().ShouldNotContain(Wording.EntriesRemoved(terminal.Location, terminal.Backup));
    }

    [Fact]
    public async Task ReportAFailedRemovalFromTerminalsSettings()
    {
        terminal = Adding(SessionEntry);
        terminal.FailTheWriteWith = new IOException("in use");

        int exitCode = await RunAsync(string.Empty, Defaults with { Remove = true, Yes = true });

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain(Wording.TerminalSetupFailed(terminal.Location, "in use"));
    }

    private static TerminalProfiles DefaultProfiles => new(OwnExecutable, new BellSound.File(NotifyMessaging), new BellSound.File(ProximityNotification));

    private static TerminalProfileEntry CaderEntry => TerminalProfiles.Entries[0];

    private static TerminalProfileEntry SessionEntry => TerminalProfiles.Entries[1];

    /// <summary>Terminal has generated both profiles and lists only those not given here, so it hides these.</summary>
    private static FakeTerminalSettings Hiding(params TerminalProfileEntry[] hidden)
    {
        HashSet<TerminalProfileId> generated = [.. TerminalProfiles.Entries.Select(entry => entry.Id)];
        HashSet<TerminalProfileId> listed = [.. generated.Except(hidden.Select(entry => entry.Id))];

        return new FakeTerminalSettings(new TerminalProfileRecords.Read(generated, listed, new HashSet<TerminalProfileId>()));
    }

    /// <summary>Terminal lists both profiles, and these entries are exactly as setup adds them.</summary>
    private static FakeTerminalSettings Adding(params TerminalProfileEntry[] added)
    {
        HashSet<TerminalProfileId> generated = [.. TerminalProfiles.Entries.Select(entry => entry.Id)];

        return new FakeTerminalSettings(new TerminalProfileRecords.Read(generated, generated, new HashSet<TerminalProfileId>(added.Select(entry => entry.Id))));
    }

    private Task<int> RunAsync(string answers, TerminalSetupRequest? request = null)
    {
        TerminalSetupRunner runner = new(folders, fragment, terminal, settings, OwnExecutable, Media, new StringReader(answers), output, error);

        return runner.RunAsync(request ?? Defaults, CancellationToken.None);
    }

    public void Dispose()
    {
        output.Dispose();
        error.Dispose();
    }

    [Fact]
    public async Task EndTheLineOfAQuestionOnceItIsAnswered()
    {
        await RunAsync("n\nn\n");

        output.ToString().ShouldContain(Wording.WriteProfilesQuestion + Environment.NewLine);
    }
}