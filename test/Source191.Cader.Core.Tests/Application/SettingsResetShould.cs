using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class SettingsResetShould
{
    private static readonly UserConfig Chosen = new([@"D:\work"], WorktreeBase.Head, @"E:\trees", new EditorSetting("Rider", Executable: null, Arguments: null), CheckForUpdates: false, DefaultPlace: LaunchMode.CurrentBranch, DiagnosticLog: true, BeforeBranching: BeforeBranching.Pull, SessionsRefreshSeconds: 5, WorktreesRefreshSeconds: 0, RunPowerShellProfile: true);

    private static readonly Settings Settings = SettingsFile.From(Chosen, TestSettings.Home);

    private readonly SettingsReset reset = new(TestSettings.Home);

    public static TheoryData<ResetTarget> EachSetting => [.. Enum.GetValues<ResetTarget>().Where(target => target is not ResetTarget.Everything)];

    [Theory]
    [MemberData(nameof(EachSetting))]
    public void PutOneSettingBackAndKeepTheRest(ResetTarget target)
    {
        Settings after = reset.Apply(Settings, target);

        after.ShouldBe(SettingsFile.From(Without(target), TestSettings.Home));
        after.ShouldNotBe(Settings);
        reset.Decide(Settings, target).ShouldBeOfType<ResetDecision.Ask>().Changed.ShouldBe([target]);
    }

    [Fact]
    public void PutTheRootsBackAndLeaveTheWorktreeRoot()
    {
        Settings after = reset.Apply(Settings, ResetTarget.RepositoryRoots);

        after.RepositoryRoots.ShouldBe([FolderPath.From(@"C:\Users\me\source\repos")]);
        after.WorktreeRoot.ShouldBe(FolderPath.From(@"E:\trees"));
    }

    [Fact]
    public void PutEverySettingBack()
    {
        ResetDecision.Ask ask = reset.Decide(Settings, ResetTarget.Everything).ShouldBeOfType<ResetDecision.Ask>();

        ask.After.ShouldBe(SettingsFile.From(UserConfig.Missing, TestSettings.Home));
        ask.Before.ShouldBe(Settings);
        ask.Changed.ShouldBe(EachSetting.Select(row => row.Data));
    }

    [Fact]
    public void NameAWorktreeRootThatMovesWithTheRoots()
    {
        Settings beside = SettingsFile.From(new UserConfig([@"D:\work\repos"]), TestSettings.Home);

        reset.Decide(beside, ResetTarget.Everything).ShouldBeOfType<ResetDecision.Ask>().Changed.ShouldBe([ResetTarget.RepositoryRoots, ResetTarget.WorktreeRoot]);
    }

    [Theory]
    [InlineData(ResetTarget.RepositoryRoots)]
    [InlineData(ResetTarget.WorktreeRoot)]
    [InlineData(ResetTarget.OpenFolderWith)]
    [InlineData(ResetTarget.DefaultBase)]
    [InlineData(ResetTarget.BeforeBranching)]
    [InlineData(ResetTarget.DefaultPlace)]
    [InlineData(ResetTarget.SessionsRefresh)]
    [InlineData(ResetTarget.WorktreesRefresh)]
    [InlineData(ResetTarget.CheckForUpdates)]
    [InlineData(ResetTarget.DiagnosticLog)]
    [InlineData(ResetTarget.Everything)]
    public void FindNothingToResetInTheDefaults(ResetTarget target)
    {
        Settings defaults = SettingsFile.From(UserConfig.Missing, TestSettings.Home);

        reset.Decide(defaults, target).ShouldBe(new ResetDecision.AlreadyDefault(target));
    }

    [Fact]
    public void LeaveThePowerShellProfileOffAndWrittenAfterAReset()
    {
        Settings after = reset.Apply(Settings, ResetTarget.PowerShellProfile);

        after.RunPowerShellProfile.ShouldBeFalse();
        SettingsFile.ToConfig(after).RunPowerShellProfile.ShouldBe(false);
    }

    private static UserConfig Without(ResetTarget target) => target switch
    {
        ResetTarget.RepositoryRoots => Chosen with { RepositoryRoots = null },
        ResetTarget.WorktreeRoot => Chosen with { WorktreeRoot = null },
        ResetTarget.OpenFolderWith => Chosen with { Editor = null },
        ResetTarget.DefaultBase => Chosen with { DefaultBase = null },
        ResetTarget.BeforeBranching => Chosen with { BeforeBranching = null },
        ResetTarget.DefaultPlace => Chosen with { DefaultPlace = null },
        ResetTarget.PowerShellProfile => Chosen with { RunPowerShellProfile = null },
        ResetTarget.SessionsRefresh => Chosen with { SessionsRefreshSeconds = null },
        ResetTarget.WorktreesRefresh => Chosen with { WorktreesRefreshSeconds = null },
        ResetTarget.CheckForUpdates => Chosen with { CheckForUpdates = null },
        ResetTarget.DiagnosticLog => Chosen with { DiagnosticLog = null },
        ResetTarget.Everything => UserConfig.Missing,
    };
}