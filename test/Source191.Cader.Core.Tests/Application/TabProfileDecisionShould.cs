using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>The PowerShell profile setting decided once at the console's start: on for an install used before, off for a new one.</summary>
public sealed class TabProfileDecisionShould
{
    private static readonly UserConfig EarlierFile = new([@"D:\work"], WorktreeBase.Head, @"E:\trees", new EditorSetting("Rider", Executable: null, Arguments: null), DiagnosticLog: true, SessionsRefreshSeconds: 5);

    private readonly InMemoryState state = new();
    private readonly DiagnosticLog log = new(new FakeTimeProvider(Fixtures.Noon), []);

    [Fact]
    public async Task RunTheProfileForAnInstallUsedBeforeAndKeepEveryOtherSetting()
    {
        await state.WriteConfigAsync(EarlierFile);
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.26.0"));
        CurrentSettings settings = await CurrentSettings.LoadAsync(state, TestSettings.Home);

        (await Decide(settings)).ShouldBeTrue();

        settings.Value.RunPowerShellProfile.ShouldBeTrue();
        (await state.ReadConfigAsync()).ShouldBe(EarlierFile with { RunPowerShellProfile = true });
        log.Snapshot().ShouldBeEmpty();
    }

    [Fact]
    public async Task RunTheProfileForAnInstallUsedBeforeThatNeverSavedASetting()
    {
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.26.0"));
        CurrentSettings settings = await CurrentSettings.LoadAsync(state, TestSettings.Home);

        (await Decide(settings)).ShouldBeTrue();

        (await state.ReadConfigAsync()).RunPowerShellProfile.ShouldBe(true);
        SettingsFile.From(await state.ReadConfigAsync(), TestSettings.Home).ShouldBe(SettingsFile.From(UserConfig.Missing, TestSettings.Home).WithPowerShellProfile(true));
    }

    [Fact]
    public async Task SkipTheProfileForANewInstallAndSaySoInTheFile()
    {
        CurrentSettings settings = await CurrentSettings.LoadAsync(state, TestSettings.Home);

        (await Decide(settings)).ShouldBeTrue();

        settings.Value.RunPowerShellProfile.ShouldBeFalse();
        (await state.ReadConfigAsync()).RunPowerShellProfile.ShouldBe(false, customMessage: "a new install's second start finds a run recorded, so the first must write its answer down");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LeaveADecidedSettingAsItIs(bool run)
    {
        UserConfig decided = EarlierFile with { RunPowerShellProfile = run };
        await state.WriteConfigAsync(decided);
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.26.0"));
        CurrentSettings settings = await CurrentSettings.LoadAsync(state, TestSettings.Home);
        state.HoldNextConfigWrite(Task.FromException(new InvalidOperationException("config.json must not be written")));

        (await Decide(settings)).ShouldBeFalse();

        settings.Value.RunPowerShellProfile.ShouldBe(run);
        (await state.ReadConfigAsync()).ShouldBe(decided);
    }

    [Fact]
    public async Task LeaveAFileThatCannotBeReadAsItIs()
    {
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.26.0"));
        state.ConfigUnreadable = true;
        CurrentSettings settings = await CurrentSettings.LoadAsync(state, TestSettings.Home);
        state.HoldNextConfigWrite(Task.FromException(new InvalidOperationException("config.json must not be written")));

        (await Decide(settings)).ShouldBeFalse();

        settings.Value.RunPowerShellProfile.ShouldBeFalse();
        log.Snapshot().ShouldBeEmpty(customMessage: "an unreadable file is left alone, not tried and refused on every start");
    }

    [Theory]
    [MemberData(nameof(WriteFailures))]
    public async Task RecordAFailedSaveAndCarryOn(Exception failure)
    {
        await state.WriteLastRunAsync(ReleaseVersions.Version("0.26.0"));
        CurrentSettings settings = await CurrentSettings.LoadAsync(state, TestSettings.Home);
        state.HoldNextConfigWrite(Task.FromException(failure));

        (await Decide(settings)).ShouldBeFalse();

        settings.Value.RunPowerShellProfile.ShouldBeFalse();
        log.Snapshot().ShouldHaveSingleItem().Event.ShouldBeOfType<Failed>().Site.ShouldBe(FailureSite.TabProfileDecision);
    }

    public static TheoryData<Exception> WriteFailures => [new IOException("disc full"), new UnauthorizedAccessException("denied")];

    private Task<bool> Decide(CurrentSettings settings) => new TabProfileDecision(state, state, settings, log).DecideAsync();
}