using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Actions;

/// <summary>A setting's dialog saves only its own setting, over the settings current when the save runs.</summary>
public sealed class SaveSettingsHandlerShould
{
    private const string Repos = @"C:\Users\me\source\repos";

    private static readonly EditorChoice Sublime = EditorChoice.Custom(@"C:\Tools\subl.exe", ["-n", "say \"hi\"", "", "{folder}"]);

    /// <summary>Every setting at its default but the update check off and the log on, which no dialog edits.</summary>
    private static readonly Settings Current = Make([Repos], @"D:\worktrees", EditorChoice.VsCode, WorktreeBase.RemoteDefault, LaunchMode.NewWorktree, BeforeBranching.Fetch, 60, 300).WithUpdateCheckToggled().WithDiagnosticLogToggled();

    /// <summary>Every setting different from <see cref="Current"/>, with the toggles at their defaults.</summary>
    private static readonly Settings Dialogs = Make([@"D:\work"], @"E:\trees", Sublime, WorktreeBase.Head, LaunchMode.CurrentBranch, BeforeBranching.None, 30, 90);

    public static TheoryData<SettingsScope, Settings> Scopes => new()
    {
        { new SettingsScope.Roots(), Make([@"D:\work"], @"D:\worktrees", EditorChoice.VsCode, WorktreeBase.RemoteDefault, LaunchMode.NewWorktree, BeforeBranching.Fetch, 60, 300) },
        { new SettingsScope.WorktreeRoot(), Make([Repos], @"E:\trees", EditorChoice.VsCode, WorktreeBase.RemoteDefault, LaunchMode.NewWorktree, BeforeBranching.Fetch, 60, 300) },
        { new SettingsScope.Editor(), Make([Repos], @"D:\worktrees", Sublime, WorktreeBase.RemoteDefault, LaunchMode.NewWorktree, BeforeBranching.Fetch, 60, 300) },
        { new SettingsScope.Base(), Make([Repos], @"D:\worktrees", EditorChoice.VsCode, WorktreeBase.Head, LaunchMode.NewWorktree, BeforeBranching.Fetch, 60, 300) },
        { new SettingsScope.Place(), Make([Repos], @"D:\worktrees", EditorChoice.VsCode, WorktreeBase.RemoteDefault, LaunchMode.CurrentBranch, BeforeBranching.Fetch, 60, 300) },
        { new SettingsScope.BeforeBranching(), Make([Repos], @"D:\worktrees", EditorChoice.VsCode, WorktreeBase.RemoteDefault, LaunchMode.NewWorktree, BeforeBranching.None, 60, 300) },
        { new SettingsScope.SessionsRefresh(), Make([Repos], @"D:\worktrees", EditorChoice.VsCode, WorktreeBase.RemoteDefault, LaunchMode.NewWorktree, BeforeBranching.Fetch, 30, 300) },
        { new SettingsScope.WorktreesRefresh(), Make([Repos], @"D:\worktrees", EditorChoice.VsCode, WorktreeBase.RemoteDefault, LaunchMode.NewWorktree, BeforeBranching.Fetch, 60, 90) },
    };

    private static Settings Make(string[] roots, string worktreeRoot, EditorChoice editor, WorktreeBase defaultBase, LaunchMode place, BeforeBranching beforeBranching, int sessionsSeconds, int worktreesSeconds)
    {
        return Settings.Resolve([.. roots.Select(FolderPath.From)], new WorktreeRootChoice.At(FolderPath.From(worktreeRoot)), editor, defaultBase, TestSettings.Home, Settings.ChecksForUpdatesWhenUnset, place, Settings.DiagnosticLogWhenUnset, beforeBranching, RefreshInterval.From(sessionsSeconds), RefreshInterval.From(worktreesSeconds));
    }

    [Theory]
    [MemberData(nameof(Scopes))]
    public async Task SaveOnlyTheScopesSettingAndReportSettingsSaved(SettingsScope scope, Settings saved)
    {
        InMemoryState state = new();
        CurrentSettings current = new(Current, state);
        Settings expected = saved.WithUpdateCheckToggled().WithDiagnosticLogToggled();

        object outcome = await new SaveSettingsHandler(current, TestSettings.Home).HandleAsync(new SaveSettings(Dialogs, scope), CancellationToken.None);

        outcome.ShouldBe(new SaveSettingsOutcome());
        current.Value.ShouldBe(expected);
        SettingsFile.From(await state.ReadConfigAsync(), TestSettings.Home).ShouldBe(expected);
    }

    [Fact]
    public async Task KeepAToggleWhoseSaveWasRunningWhenTheDialogOpened()
    {
        InMemoryState state = new();
        CurrentSettings current = new(TestSettings.For(Repos), state);
        TaskCompletionSource written = new(TaskCreationOptions.RunContinuationsAsynchronously);
        state.HoldNextConfigWrite(written.Task);
        Task<Settings> toggle = current.UpdateAsync(settings => settings.WithUpdateCheckToggled());
        SettingsState opened = SettingsState.Open(current.Value, new SettingsScope.WorktreeRoot(), _ => true, _ => true);
        SettingsState typed = SettingsView.Reduce(opened, new SettingsInput.WorktreeRootChanged(@"E:\trees")).State;
        Settings dialogs = SettingsView.Reduce(typed, new SettingsInput.Save()).Effect.ShouldBeOfType<SettingsEffect.Save>().Settings;

        Task<Outcome> save = new SaveSettingsHandler(current, TestSettings.Home).HandleAsync(new SaveSettings(dialogs, new SettingsScope.WorktreeRoot()), CancellationToken.None);
        written.SetResult();
        await Task.WhenAll(toggle, save);

        Settings expected = TestSettings.For([Repos], @"E:\trees").WithUpdateCheckToggled();
        current.Value.ShouldBe(expected);
        SettingsFile.From(await state.ReadConfigAsync(), TestSettings.Home).ShouldBe(expected);
    }
}