using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class ToggleTabProfileHandlerShould
{
    [Fact]
    public async Task RunTheProfileAndSaveIt()
    {
        InMemoryState state = new();
        CurrentSettings current = new(TestSettings.For(@"C:\Users\me\source\repos"), state);

        Outcome outcome = await new ToggleTabProfileHandler(current).HandleAsync(new ToggleTabProfile(), CancellationToken.None);

        outcome.ShouldBe(new ToggleTabProfileOutcome(On: true));
        current.Value.RunPowerShellProfile.ShouldBeTrue();
        (await state.ReadConfigAsync()).RunPowerShellProfile.ShouldBe(true);
    }

    [Fact]
    public async Task SkipTheProfileAgainAndSaveThat()
    {
        InMemoryState state = new();
        CurrentSettings current = new(TestSettings.For(@"C:\Users\me\source\repos").WithPowerShellProfile(true), state);

        Outcome outcome = await new ToggleTabProfileHandler(current).HandleAsync(new ToggleTabProfile(), CancellationToken.None);

        outcome.ShouldBe(new ToggleTabProfileOutcome(On: false));
        current.Value.RunPowerShellProfile.ShouldBeFalse();
        (await state.ReadConfigAsync()).RunPowerShellProfile.ShouldBe(false, customMessage: "a saved file always names the setting, so the start never decides it again");
    }

    [Fact]
    public async Task KeepADiagnosticLogToggleMadeMeanwhile()
    {
        InMemoryState state = new();
        CurrentSettings current = new(TestSettings.For(@"C:\Users\me\source\repos"), state);
        TaskCompletionSource written = new(TaskCreationOptions.RunContinuationsAsynchronously);
        state.HoldNextConfigWrite(written.Task);

        Task<Outcome> logToggled = new ToggleDiagnosticLogHandler(current, TestSettings.DiagnosticLogFile).HandleAsync(new ToggleDiagnosticLog(), CancellationToken.None);
        Task<Outcome> profileToggled = new ToggleTabProfileHandler(current).HandleAsync(new ToggleTabProfile(), CancellationToken.None);
        written.SetResult();
        await Task.WhenAll(logToggled, profileToggled);

        Settings saved = SettingsFile.From(await state.ReadConfigAsync(), TestSettings.Home);
        saved.DiagnosticLog.ShouldBeTrue();
        saved.RunPowerShellProfile.ShouldBeTrue();
        current.Value.ShouldBe(saved);
    }
}
