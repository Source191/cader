using Source191.Cader.Application;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Core.Tests.Application;

public sealed class SettingsFileShould
{
    private static readonly FolderPath Home = FolderPath.From(@"C:\Users\me");

    [Fact]
    public void ResolveAMissingConfigToTheDefaults()
    {
        Settings settings = SettingsFile.From(UserConfig.Missing, Home);

        settings.RepositoryRoots.ShouldBe([FolderPath.From(@"C:\Users\me\source\repos")]);
        settings.WorktreeRoot.ShouldBe(FolderPath.From(@"C:\Users\me\source\worktrees"));
        settings.Editor.ShouldBe(EditorChoice.VsCode);
        settings.DefaultBase.ShouldBe(WorktreeBase.RemoteDefault);
        settings.DefaultPlace.ShouldBe(LaunchMode.NewWorktree);
    }

    [Fact]
    public void CheckForUpdatesWhenTheFileSaysNothing()
    {
        SettingsFile.From(UserConfig.Missing, Home).CheckForUpdates.ShouldBeTrue();
        SettingsFile.From(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null), Home).CheckForUpdates.ShouldBeTrue();
    }

    [Fact]
    public void ReadAndWriteTheUpdateCheckTurnedOff()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null, CheckForUpdates: false), Home);

        settings.CheckForUpdates.ShouldBeFalse();
        SettingsFile.ToConfig(settings).CheckForUpdates.ShouldBe(false);
        SettingsFile.ToConfig(SettingsFile.From(UserConfig.Missing, Home)).CheckForUpdates.ShouldBeNull();
    }

    [Fact]
    public void LeaveTheDiagnosticLogOffWhenTheFileSaysNothing()
    {
        SettingsFile.From(UserConfig.Missing, Home).DiagnosticLog.ShouldBeFalse();
        SettingsFile.From(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null), Home).DiagnosticLog.ShouldBeFalse();
    }

    [Fact]
    public void ReadAndWriteTheDiagnosticLogTurnedOn()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null, DiagnosticLog: true), Home);

        settings.DiagnosticLog.ShouldBeTrue();
        SettingsFile.ToConfig(settings).DiagnosticLog.ShouldBe(true);
        SettingsFile.ToConfig(SettingsFile.From(UserConfig.Missing, Home)).DiagnosticLog.ShouldBeNull();
    }

    [Fact]
    public void SkipThePowerShellProfileWhenTheFileSaysNothing()
    {
        SettingsFile.From(UserConfig.Missing, Home).RunPowerShellProfile.ShouldBeFalse();
        SettingsFile.From(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null), Home).RunPowerShellProfile.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReadAndAlwaysWriteThePowerShellProfile(bool run)
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null, RunPowerShellProfile: run), Home);

        settings.RunPowerShellProfile.ShouldBe(run);
        SettingsFile.ToConfig(settings).RunPowerShellProfile.ShouldBe(run);
    }

    [Fact]
    public void TellThePowerShellProfileApart()
    {
        UserConfig config = SettingsFile.ToConfig(SettingsFile.From(UserConfig.Missing, Home));

        config.ShouldNotBe(config with { RunPowerShellProfile = true });
    }

    [Fact]
    public void FetchBeforeBranchingWhenTheFileSaysNothing()
    {
        SettingsFile.From(UserConfig.Missing, Home).BeforeBranching.ShouldBe(BeforeBranching.Fetch);
        SettingsFile.From(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null), Home).BeforeBranching.ShouldBe(BeforeBranching.Fetch);
    }

    [Fact]
    public void ReadAndWriteBeforeBranching()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null, BeforeBranching: BeforeBranching.Pull), Home);

        settings.BeforeBranching.ShouldBe(BeforeBranching.Pull);
        SettingsFile.ToConfig(settings).BeforeBranching.ShouldBe(BeforeBranching.Pull);
        SettingsFile.ToConfig(SettingsFile.From(UserConfig.Missing, Home)).BeforeBranching.ShouldBeNull();
    }

    [Theory]
    [InlineData(7)]
    [InlineData(-1)]
    public void ReadAnUndefinedBeforeBranchingAsFetchAndKeepTheRoots(int undefined)
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null, BeforeBranching: (BeforeBranching)undefined), Home);

        settings.BeforeBranching.ShouldBe(BeforeBranching.Fetch);
        settings.RepositoryRoots.ShouldBe([FolderPath.From(@"D:\work")]);
        settings.DefaultBase.ShouldBe(WorktreeBase.Head);
    }

    [Fact]
    public void ResolveAFileFromAnEarlierVersion()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null), Home);

        settings.RepositoryRoots.ShouldBe([FolderPath.From(@"D:\work")]);
        settings.DefaultBase.ShouldBe(WorktreeBase.Head);
        settings.WorktreeRoot.ShouldBe(FolderPath.From(@"D:\worktrees"));
        settings.Editor.ShouldBe(EditorChoice.VsCode);
        settings.DefaultPlace.ShouldBe(LaunchMode.NewWorktree);
    }

    [Fact]
    public void ReadAnUndefinedBaseAsTheDefault()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], (WorktreeBase)7, WorktreeRoot: null, Editor: null), Home);

        settings.DefaultBase.ShouldBe(WorktreeBase.RemoteDefault);
    }

    [Fact]
    public void ReadAnUndefinedPlaceAsTheDefault()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], DefaultBase: null, WorktreeRoot: null, Editor: null, DefaultPlace: (LaunchMode)7), Home);

        settings.DefaultPlace.ShouldBe(LaunchMode.NewWorktree);
    }

    [Fact]
    public void ReadAndWriteTheDefaultPlace()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], DefaultBase: null, WorktreeRoot: null, Editor: null, DefaultPlace: LaunchMode.CurrentBranch), Home);

        settings.DefaultPlace.ShouldBe(LaunchMode.CurrentBranch);
        SettingsFile.ToConfig(settings).DefaultPlace.ShouldBe(LaunchMode.CurrentBranch);
        SettingsFile.ToConfig(SettingsFile.From(UserConfig.Missing, Home)).DefaultPlace.ShouldBeNull();
    }

    [Fact]
    public void SkipRootsThatAreNotFullPaths()
    {
        Settings settings = SettingsFile.From(new UserConfig(["repos", @"D:\work"], DefaultBase: null, WorktreeRoot: "trees", Editor: null), Home);

        settings.RepositoryRoots.ShouldBe([FolderPath.From(@"D:\work")]);
        settings.WorktreeRoot.ShouldBe(FolderPath.From(@"D:\worktrees"));
    }

    [Fact]
    public void ReadTheEditorPresetByName()
    {
        SettingsFile.From(new UserConfig(null, null, null, new EditorSetting("rider", null, null)), Home).Editor.ShouldBe(EditorChoice.Of(EditorPreset.Rider));
    }

    [Fact]
    public void ReadAnOldCursorPresetAsVsCode()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], null, null, new EditorSetting("Cursor", null, null)), Home);

        settings.Editor.ShouldBe(EditorChoice.VsCode);
        settings.RepositoryRoots.ShouldBe([FolderPath.From(@"D:\work")]);
    }

    [Fact]
    public void ReadAVisualStudioPreset()
    {
        SettingsFile.From(new UserConfig(null, null, null, new EditorSetting("VisualStudio", null, null)), Home).Editor.ShouldBe(EditorChoice.Of(EditorPreset.VisualStudio));
    }

    [Fact]
    public void ReadAnUnknownEditorPresetAsVsCode()
    {
        SettingsFile.From(new UserConfig(null, null, null, new EditorSetting("Notepad", null, null)), Home).Editor.ShouldBe(EditorChoice.VsCode);
    }

    [Fact]
    public void ReadAPresetNumberNoEditorHasAsVsCode()
    {
        SettingsFile.From(new UserConfig(null, null, null, new EditorSetting("99", null, null)), Home).Editor.ShouldBe(EditorChoice.VsCode);
    }

    [Fact]
    public void ReadACustomEditorWithoutAPlaceholderAsVsCode()
    {
        SettingsFile.From(new UserConfig(null, null, null, new EditorSetting("Custom", @"C:\Tools\subl.exe", ["-n"])), Home).Editor.ShouldBe(EditorChoice.VsCode);
    }

    [Fact]
    public void KeepACustomEditorWhoseExecutableIsMissing()
    {
        EditorChoice editor = SettingsFile.From(new UserConfig(null, null, null, new EditorSetting("Custom", @"E:\Tools\subl.exe", ["{folder}"])), Home).Editor;

        editor.Preset.ShouldBe(EditorPreset.Custom, "drive E: may simply not be attached; f reports it");
        editor.Executable.ShouldBe(@"E:\Tools\subl.exe");
    }

    [Fact]
    public void RoundTripThroughTheFileRecord()
    {
        Settings settings = Settings.Resolve([FolderPath.From(@"C:\repos"), FolderPath.From(@"D:\work")], new WorktreeRootChoice.At(FolderPath.From(@"E:\trees")), EditorChoice.Custom(@"C:\Tools\subl.exe", ["-n", "{folder}"]), WorktreeBase.Head, Home, checkForUpdates: Settings.ChecksForUpdatesWhenUnset, defaultPlace: LaunchMode.CurrentBranch, diagnosticLog: Settings.DiagnosticLogWhenUnset, beforeBranching: BeforeBranching.None, sessionsRefresh: RefreshTimes.Sessions, worktreesRefresh: RefreshTimes.Worktrees);

        UserConfig config = SettingsFile.ToConfig(settings);

        config.ShouldBe(new UserConfig([@"C:\repos", @"D:\work"], WorktreeBase.Head, @"E:\trees", new EditorSetting("Custom", @"C:\Tools\subl.exe", ["-n", "{folder}"]), DefaultPlace: LaunchMode.CurrentBranch, BeforeBranching: BeforeBranching.None, RunPowerShellProfile: false));
        config.ShouldNotBe(config with { BeforeBranching = BeforeBranching.Pull });
        SettingsFile.From(config, Home).ShouldBe(settings);
    }

    [Fact]
    public void ReadAMissingSessionsRefreshAsThirtySeconds()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"]), Home);

        settings.SessionsRefresh.ShouldBe(RefreshInterval.From(30));
        settings.WorktreesRefresh.ShouldBe(RefreshInterval.From(15));
    }

    [Fact]
    public void KeepASavedFiveSeconds()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], SessionsRefreshSeconds: 5), Home);

        settings.SessionsRefresh.ShouldBe(RefreshInterval.From(5));
    }

    [Fact]
    public void ReadIntervalsOutOfRangeAsTheirDefaultsAndKeepTheRest()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], SessionsRefreshSeconds: -1, WorktreesRefreshSeconds: 86400), Home);

        settings.SessionsRefresh.ShouldBe(RefreshInterval.From(30));
        settings.WorktreesRefresh.ShouldBe(RefreshInterval.From(15));
        settings.RepositoryRoots.ShouldBe([FolderPath.From(@"D:\work")]);
    }

    [Fact]
    public void ReadAndWriteTheIntervals()
    {
        Settings settings = SettingsFile.From(new UserConfig([@"D:\work"], SessionsRefreshSeconds: 45, WorktreesRefreshSeconds: 0), Home);

        settings.SessionsRefresh.ShouldBe(RefreshInterval.From(45));
        settings.WorktreesRefresh.ShouldBe(RefreshInterval.Off);
        SettingsFile.ToConfig(settings).SessionsRefreshSeconds.ShouldBe(45);
        SettingsFile.ToConfig(settings).WorktreesRefreshSeconds.ShouldBe(0);
    }

    [Fact]
    public void LeaveOutEverySettingWithAConstantDefaultWhileItHasIt()
    {
        UserConfig config = SettingsFile.ToConfig(SettingsFile.From(UserConfig.Missing, Home));

        config.ShouldBe(new UserConfig([Home.Combine(@"source\repos").Value], WorktreeRoot: Home.Combine(@"source\worktrees").Value, Editor: new EditorSetting("VsCode", Executable: null, Arguments: null), RunPowerShellProfile: false));
    }

    [Fact]
    public void WriteEverySettingThatIsNotItsDefault()
    {
        UserConfig chosen = new([@"D:\work"], WorktreeBase.Head, @"E:\trees", new EditorSetting("Rider", Executable: null, Arguments: null), CheckForUpdates: false, DefaultPlace: LaunchMode.CurrentBranch, DiagnosticLog: true, BeforeBranching: BeforeBranching.Pull, SessionsRefreshSeconds: 5, WorktreesRefreshSeconds: 0, RunPowerShellProfile: true);

        SettingsFile.ToConfig(SettingsFile.From(chosen, Home)).ShouldBe(chosen);
    }

    [Fact]
    public void TellIntervalsApart()
    {
        UserConfig config = SettingsFile.ToConfig(SettingsFile.From(UserConfig.Missing, Home));

        config.ShouldNotBe(config with { SessionsRefreshSeconds = 6 });
        config.ShouldNotBe(config with { WorktreesRefreshSeconds = 16 });
    }

    [Fact]
    public void WriteAPresetWithoutACommand()
    {
        SettingsFile.ToConfig(SettingsFile.From(UserConfig.Missing, Home)).Editor.ShouldBe(new EditorSetting("VsCode", Executable: null, Arguments: null));
    }
}