using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class WordingOfResetShould
{
    [Fact]
    public void SayWhatAFasterSessionsRefreshCosts() => Question(RefreshedTab.Sessions, 30, 5).ShouldBe("""
        Sessions refresh: every 5 seconds, where it is every 30 seconds.
        That is about 720 runs of Claude Code an hour instead of 120
        (each about 2 seconds, and 190 MB while it runs).
        Most changes show within about two seconds whatever the interval.
        """.ReplaceLineEndings("\n"));

    [Fact]
    public void SetEachChangedTabApartWithABlankLine() => Wording.RefreshChangeQuestion(RefreshChange.Between(With(30, 15), With(5, 1))).ShouldBe("""
        Sessions refresh: every 5 seconds, where it is every 30 seconds.
        That is about 720 runs of Claude Code an hour instead of 120
        (each about 2 seconds, and 190 MB while it runs).
        Most changes show within about two seconds whatever the interval.

        Worktrees refresh: every second, where it is every 15 seconds.
        That is about 3600 rescans an hour instead of 240
        while the tab is shown (each reads git's status in every worktree).
        Most changes show within about two seconds whatever the interval.
        """.ReplaceLineEndings("\n"));

    [Fact] public void SayWhatAFasterWorktreesRefreshCosts() => Question(RefreshedTab.Worktrees, 15, 1).ShouldBe("""
        Worktrees refresh: every second, where it is every 15 seconds.
        That is about 3600 rescans an hour instead of 240
        while the tab is shown (each reads git's status in every worktree).
        Most changes show within about two seconds whatever the interval.
        """.ReplaceLineEndings("\n"));

    [Fact]
    public void SayHowLateASlowerRefreshShows() => Question(RefreshedTab.Sessions, 30, 60).ShouldBe("""
        Sessions refresh: every 60 seconds, where it is every 30 seconds.
        That is about 60 runs of Claude Code an hour instead of 120.
        A change the folder watches miss shows up to 60 seconds late.
        Most changes show within about two seconds whatever the interval.
        """.ReplaceLineEndings("\n"));

    [Fact]
    public void SayWhatStillRefreshesWithoutATimer()
    {
        Question(RefreshedTab.Sessions, 30, 0).ShouldBe("""
            Sessions refresh: off, where it is every 30 seconds.
            There is no timer: a change Claude Code records, showing the tab, an action and F5
            still list the sessions. A change the folder watches miss waits for one of them.
            """.ReplaceLineEndings("\n"));
        Question(RefreshedTab.Worktrees, 15, 0).ShouldBe("""
            Worktrees refresh: off, where it is every 15 seconds.
            There is no timer: a change the folder watches hear, showing the tab, an action and F5
            still rescan. Changed files and unpushed commits wait for one of them.
            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void SayWhatTurningATimerOnCosts() => Question(RefreshedTab.Worktrees, 0, 60).ShouldBe("""
        Worktrees refresh: every 60 seconds, where it is off.
        That is about 60 rescans an hour
        while the tab is shown (each reads git's status in every worktree).
        Most changes show within about two seconds whatever the interval.
        """.ReplaceLineEndings("\n"));

    [Fact]
    public void AskToResetOneSettingWithItsValueAndItsDefault() => Ask(new UserConfig(DefaultPlace: LaunchMode.CurrentBranch), ResetTarget.DefaultPlace).ShouldBe("""
        Put back to the default, and save?
          Default place: Current branch -> New worktree
        """.ReplaceLineEndings("\n"));

    [Fact]
    public void AskToResetThePowerShellProfileWithItsOnAndOff() => Ask(new UserConfig(RunPowerShellProfile: true), ResetTarget.PowerShellProfile).ShouldBe("""
        Put back to the default, and save?
          PowerShell profile: on -> off
        """.ReplaceLineEndings("\n"));

    [Fact]
    public void NameEveryRootWhenTheyAreReset() => Ask(new UserConfig([@"C:\repos", @"D:\work"], WorktreeRoot: @"E:\trees"), ResetTarget.RepositoryRoots).ShouldBe("""
        Put back to the default, and save?
          Repository roots: C:\repos, D:\work -> C:\Users\me\source\repos
        """.ReplaceLineEndings("\n"));

    [Fact]
    public void AddWhatAResetRefreshCosts() => Ask(new UserConfig(SessionsRefreshSeconds: 5), ResetTarget.SessionsRefresh).ShouldBe("""
        Put back to the default, and save?
          Sessions refresh: every 5 seconds -> every 30 seconds

        Sessions refresh: every 30 seconds, where it is every 5 seconds.
        That is about 120 runs of Claude Code an hour instead of 720.
        A change the folder watches miss shows up to 30 seconds late.
        Most changes show within about two seconds whatever the interval.
        """.ReplaceLineEndings("\n"));

    [Fact]
    public void ListEverySettingThatChangesAndSayWhatStays() => Ask(new UserConfig(DefaultBase: WorktreeBase.Head, Editor: new EditorSetting("Custom", @"C:\Tools\subl.exe", ["{folder}"]), CheckForUpdates: false, DiagnosticLog: true, BeforeBranching: BeforeBranching.None), ResetTarget.Everything).ShouldBe("""
        Put back to the default, and save?
          Open folder with: C:\Tools\subl.exe -> VS Code
          Default base: the commit checked out now (HEAD) -> origin's default branch
          Before branching: Nothing -> Fetch origin
          Check for updates: off -> on
          Diagnostic log: on -> off

        The accounts, recent repositories and created worktrees stay as they are.
        """.ReplaceLineEndings("\n"));

    [Fact]
    public void TitleAndAnswerTheQuestions()
    {
        Wording.ResetTitle(ResetTarget.WorktreeRoot).ShouldBe("Reset Worktree root");
        Wording.ResetTitle(ResetTarget.Everything).ShouldBe("Reset every setting");
        Wording.ResetButtons.ShouldBe(["Reset", "Keep"]);
        Wording.RefreshChangeTitle.ShouldBe("Change how often this refreshes");
        Wording.RefreshChangeButtons.ShouldBe(["Save", "Keep editing"]);
    }

    [Fact]
    public void NameEverySettingAsItsConfigRowDoes()
    {
        Enum.GetValues<ResetTarget>().Select(Wording.SettingName).ShouldBe(["Repository roots", "Worktree root", "Open folder with", "Default base", "Before branching", "Default place", "PowerShell profile", "Sessions refresh", "Worktrees refresh", "Check for updates", "Diagnostic log", "Every setting"]);
    }

    [Fact]
    public void SayWhatWasResetAndWhatWasNot()
    {
        Wording.Describe(new ResetSettingsOutcome(ResetTarget.SessionsRefresh)).ShouldBe("Sessions refresh is back to its default.");
        Wording.Describe(new ResetSettingsOutcome(ResetTarget.Everything)).ShouldBe("Every setting is back to its default.");
        Wording.Describe(new StatusMessage.AlreadyDefault(ResetTarget.WorktreesRefresh)).ShouldBe("Worktrees refresh is already its default.");
        Wording.Describe(new StatusMessage.AlreadyDefault(ResetTarget.Everything)).ShouldBe("Every setting is already its default.");
        Wording.Describe(new StatusMessage.ResetsOnlySettings()).ShouldBe("r resets a setting, and changes nothing here; R resets every setting.");
        Wording.Describe(new StatusMessage.Working(new ResetSettings(ResetTarget.Everything))).ShouldBe("Resetting...");
    }

    private static string Question(RefreshedTab tab, int from, int to)
    {
        Settings before = tab is RefreshedTab.Sessions ? With(from, 15) : With(30, from);
        Settings after = tab is RefreshedTab.Sessions ? With(to, 15) : With(30, to);

        return Wording.RefreshChangeQuestion(RefreshChange.Between(before, after));
    }

    private static Settings With(int sessions, int worktrees) => SettingsFile.From(new UserConfig(SessionsRefreshSeconds: sessions, WorktreesRefreshSeconds: worktrees), TestSettings.Home);

    private static string Ask(UserConfig config, ResetTarget target) =>
        Wording.ResetQuestion(new SettingsReset(TestSettings.Home).Decide(SettingsFile.From(config, TestSettings.Home), target).ShouldBeOfType<ResetDecision.Ask>());
}