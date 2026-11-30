using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class ResetSettingsHandlerShould
{
    private readonly InMemoryState state = new();

    [Fact]
    public async Task SaveTheSettingAtItsDefault()
    {
        CurrentSettings settings = new(SettingsFile.From(new UserConfig([@"D:\work"], SessionsRefreshSeconds: 5), TestSettings.Home), state);

        (await Handler(settings).HandleAsync(new ResetSettings(ResetTarget.SessionsRefresh), CancellationToken.None)).ShouldBe(new ResetSettingsOutcome(ResetTarget.SessionsRefresh));

        settings.Value.SessionsRefresh.ShouldBe(RefreshInterval.From(30));
        (await state.ReadConfigAsync()).SessionsRefreshSeconds.ShouldBeNull();
        (await state.ReadConfigAsync()).RepositoryRoots.ShouldBe([@"D:\work"]);
    }

    [Fact]
    public async Task SaveEverySettingAtItsDefault()
    {
        CurrentSettings settings = new(SettingsFile.From(new UserConfig([@"D:\work"], SessionsRefreshSeconds: 5, DiagnosticLog: true), TestSettings.Home), state);

        await Handler(settings).HandleAsync(new ResetSettings(ResetTarget.Everything), CancellationToken.None);

        settings.Value.ShouldBe(SettingsFile.From(UserConfig.Missing, TestSettings.Home));
    }

    [Fact]
    public async Task KeepAToggleBeingSaved()
    {
        CurrentSettings settings = new(SettingsFile.From(new UserConfig([@"D:\work"], SessionsRefreshSeconds: 5), TestSettings.Home), state);

        Task<Settings> toggling = settings.UpdateAsync(current => current.WithDiagnosticLogToggled());
        await Handler(settings).HandleAsync(new ResetSettings(ResetTarget.SessionsRefresh), CancellationToken.None);
        await toggling;

        settings.Value.DiagnosticLog.ShouldBeTrue();
        settings.Value.SessionsRefresh.ShouldBe(RefreshInterval.From(30));
    }

    private static ResetSettingsHandler Handler(CurrentSettings settings) => new(settings, new SettingsReset(TestSettings.Home));
}