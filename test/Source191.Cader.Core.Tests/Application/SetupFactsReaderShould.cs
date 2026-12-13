using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class SetupFactsReaderShould
{
    private const string SettingsFile = @"C:\Users\me\AppData\Local\Cader\config.json";

    private static readonly ClaudeFolder Folder = new ClaudeFolder.Unset(FolderPath.From(@"C:\Users\me\.claude"));

    private static readonly LogFiles NoLogFiles = new(new LogFileOnDisc.Absent(TestSettings.DiagnosticLogFile), new LogFileOnDisc.Absent(TestSettings.DiagnosticLogFile + ".1"));

    private readonly DiagnosticLog log = new(new FakeTimeProvider(Fixtures.Noon), []);

    [Fact]
    public async Task ReadEverythingSetUp()
    {
        FakeTerminalFragment fragment = new FakeTerminalFragment().Installed();
        InMemoryState state = new();
        DateTimeOffset nine = new(2026, 10, 30, 9, 12, 0, TimeSpan.Zero);
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(nine, new NewestRelease.Found(ReleaseVersions.Version("0.18.0"))));
        SetupFactsReader reader = new(fragment, new FakeTerminalSettings(), new FakeClaudeSettings(new NotificationChannelState.Configured(NotificationChannelState.TerminalBell)), state, new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        SetupFacts facts = await reader.ReadAsync(TestContext.Current.CancellationToken);

        facts.ShouldBe(new SetupFacts(TestSettings.ThisCopy, new SetupState.At(SettingsFile), new SetupState.Folder(Folder), new SetupState.LogFile(NoLogFiles), new SetupState.At(fragment.Location), new SetupState.Enabled(), TestSettings.GitHubCli, TestSettings.AzureCli, new SetupState.Checked(nine, new NewestRelease.Found(ReleaseVersions.Version("0.18.0")))));
    }

    [Fact]
    public async Task ReadNothingSetUp()
    {
        SetupFactsReader reader = new(new FakeTerminalFragment(), new FakeTerminalSettings(), new FakeClaudeSettings(new NotificationChannelState.Unset()), new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        SetupFacts facts = await reader.ReadAsync(TestContext.Current.CancellationToken);

        facts.ShouldBe(new SetupFacts(TestSettings.ThisCopy, new SetupState.At(SettingsFile), new SetupState.Folder(Folder), new SetupState.LogFile(NoLogFiles), new SetupState.NotSetUp(), new SetupState.NotSetUp(), TestSettings.GitHubCli, TestSettings.AzureCli, new SetupState.Never()));
    }

    [Fact]
    public async Task ReadTheCopiesAsUnreadableOnTheirOwn()
    {
        InstalledCopies refused = new(TestSettings.ThisCopy.Program, InstallKind.Script, UpdateChannel.Stable, TestSettings.Home.Combine(@"AppData\Local"), FolderPath.From(@"C:\Program Files"), [], new FakeFolders().WithDirectory(@"C:\Program Files\WinGet\Packages").Refusing(@"C:\Program Files\WinGet\Packages"));
        SetupFactsReader reader = new(new FakeTerminalFragment(), new FakeTerminalSettings(), new FakeClaudeSettings(new NotificationChannelState.Unset()), new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, refused, TestSettings.Tools, SettingsFile, log);

        SetupFacts facts = await reader.ReadAsync(TestContext.Current.CancellationToken);

        facts.ThisCopy.ShouldBe(new SetupState.Unreadable());
        facts.SettingsFile.ShouldBe(new SetupState.At(SettingsFile));
    }

    [Fact]
    public async Task CarryTheClaudeFolderItWasGiven()
    {
        ClaudeFolder personal = new ClaudeFolder.FromVariable(FolderPath.From(@"C:\Users\me\.claude-personal"));
        SetupFactsReader reader = new(new FakeTerminalFragment(), new FakeTerminalSettings(), new FakeClaudeSettings(), new InMemoryState(), new FakeDiagnosticLogFiles(), personal, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        (await reader.ReadAsync(TestContext.Current.CancellationToken)).ClaudeFolder.ShouldBe(new SetupState.Folder(personal));
    }

    [Fact]
    public async Task ReadBothDiagnosticLogFiles()
    {
        FakeDiagnosticLogFiles files = new FakeDiagnosticLogFiles().WithCurrent(2_516_582).WithOlder(10_485_700);
        SetupFactsReader reader = new(new FakeTerminalFragment(), new FakeTerminalSettings(), new FakeClaudeSettings(new NotificationChannelState.Unset()), new InMemoryState(), files, Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        LogFiles expected = new(new LogFileOnDisc.Written(TestSettings.DiagnosticLogFile, 2_516_582), new LogFileOnDisc.Written(TestSettings.DiagnosticLogFile + ".1", 10_485_700));
        (await reader.ReadAsync(TestContext.Current.CancellationToken)).DiagnosticLogFile.ShouldBe(new SetupState.LogFile(expected));
    }

    [Fact]
    public async Task ReadNoDiagnosticLogFileAsBothAbsent()
    {
        SetupFactsReader reader = new(new FakeTerminalFragment(), new FakeTerminalSettings(), new FakeClaudeSettings(new NotificationChannelState.Unset()), new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        (await reader.ReadAsync(TestContext.Current.CancellationToken)).DiagnosticLogFile.ShouldBe(new SetupState.LogFile(NoLogFiles));
    }

    [Fact]
    public async Task ReadTheProfilesAsHiddenWhenTerminalHidesOne()
    {
        FakeTerminalFragment fragment = new FakeTerminalFragment().Installed();
        HashSet<TerminalProfileId> generated = [.. TerminalProfiles.Entries.Select(entry => entry.Id)];
        FakeTerminalSettings terminal = new(new TerminalProfileRecords.Read(generated, new HashSet<TerminalProfileId>([TerminalProfiles.Entries[0].Id]), new HashSet<TerminalProfileId>()));
        SetupFactsReader reader = new(fragment, terminal, new FakeClaudeSettings(), new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        (await reader.ReadAsync(TestContext.Current.CancellationToken)).TerminalProfiles.ShouldBe(new SetupState.HiddenByTerminal(fragment.Location));
    }

    [Theory]
    [MemberData(nameof(UnhelpfulRecords))]
    public async Task ReadTheProfilesAsInstalledWhenTerminalsFilesSayNothing(TerminalProfileRecords records)
    {
        FakeTerminalFragment fragment = new FakeTerminalFragment().Installed();
        SetupFactsReader reader = new(fragment, new FakeTerminalSettings(records), new FakeClaudeSettings(), new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        (await reader.ReadAsync(TestContext.Current.CancellationToken)).TerminalProfiles.ShouldBe(new SetupState.At(fragment.Location));
    }

    public static TheoryData<TerminalProfileRecords> UnhelpfulRecords => [new TerminalProfileRecords.Missing(), new TerminalProfileRecords.Unreadable("not JSON")];

    [Fact]
    public async Task ReadTheProfilesAsNotSetUpWithNoFragmentWhateverTerminalSays()
    {
        HashSet<TerminalProfileId> generated = [.. TerminalProfiles.Entries.Select(entry => entry.Id)];
        FakeTerminalSettings terminal = new(new TerminalProfileRecords.Read(generated, new HashSet<TerminalProfileId>(), new HashSet<TerminalProfileId>()));
        SetupFactsReader reader = new(new FakeTerminalFragment(), terminal, new FakeClaudeSettings(), new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        (await reader.ReadAsync(TestContext.Current.CancellationToken)).TerminalProfiles.ShouldBe(new SetupState.NotSetUp());
    }

    [Fact]
    public async Task CallAMissingClaudeSettingsFileNotSetUp()
    {
        SetupFactsReader reader = new(new FakeTerminalFragment(), new FakeTerminalSettings(), new FakeClaudeSettings(new NotificationChannelState.Missing()), new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        SetupFacts facts = await reader.ReadAsync(TestContext.Current.CancellationToken);

        facts.ClaudeBell.ShouldBe(new SetupState.NotSetUp());
    }

    [Fact]
    public async Task NameAnotherChannel()
    {
        SetupFactsReader reader = new(new FakeTerminalFragment(), new FakeTerminalSettings(), new FakeClaudeSettings(new NotificationChannelState.Configured("iterm2")), new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        (await reader.ReadAsync(TestContext.Current.CancellationToken)).ClaudeBell.ShouldBe(new SetupState.OtherChannel("iterm2"));
    }

    [Fact]
    public async Task KeepTheOtherFactsWhenClaudesSettingsAreUnreadable()
    {
        SetupFactsReader reader = new(new FakeTerminalFragment().Installed(), new FakeTerminalSettings(), new FakeClaudeSettings(new NotificationChannelState.Unreadable("not JSON")), new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        SetupFacts facts = await reader.ReadAsync(TestContext.Current.CancellationToken);

        facts.ClaudeBell.ShouldBe(new SetupState.Unreadable());
        facts.TerminalProfiles.ShouldBeOfType<SetupState.At>();
    }

    [Fact]
    public async Task KeepTheOtherFactsWhenAReadThrows()
    {
        FakeClaudeSettings claude = new() { FailTheReadWith = new IOException("locked") };
        SetupFactsReader reader = new(new FakeTerminalFragment().Installed(), new FakeTerminalSettings(), claude, new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        SetupFacts facts = await reader.ReadAsync(TestContext.Current.CancellationToken);

        facts.ClaudeBell.ShouldBe(new SetupState.Unreadable());
        facts.TerminalProfiles.ShouldBeOfType<SetupState.At>();
    }

    [Fact]
    public async Task RecordAnUnreadablePiece()
    {
        FakeClaudeSettings claude = new() { FailTheReadWith = new IOException("locked") };
        SetupFactsReader reader = new(new FakeTerminalFragment().Installed(), new FakeTerminalSettings(), claude, new InMemoryState(), new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        await reader.ReadAsync(TestContext.Current.CancellationToken);

        Failed failed = log.Snapshot().Single().Event.ShouldBeOfType<Failed>();
        failed.Site.ShouldBe(FailureSite.Load);
        failed.What.ShouldBe(CodeName.For(typeof(SetupFactsReader)));
    }

    [Fact]
    public async Task ReadTheLastCheckAsUnreadableOnItsOwn()
    {
        InMemoryState refused = new();
        refused.FailUpdateCheckReads(new IOException("the record is held"));
        SetupFactsReader reader = new(new FakeTerminalFragment(), new FakeTerminalSettings(), new FakeClaudeSettings(new NotificationChannelState.Unset()), refused, new FakeDiagnosticLogFiles(), Folder, TestSettings.Copies, TestSettings.Tools, SettingsFile, log);

        SetupFacts facts = await reader.ReadAsync(TestContext.Current.CancellationToken);

        facts.ShouldBe(new SetupFacts(TestSettings.ThisCopy, new SetupState.At(SettingsFile), new SetupState.Folder(Folder), new SetupState.LogFile(NoLogFiles), new SetupState.NotSetUp(), new SetupState.NotSetUp(), TestSettings.GitHubCli, TestSettings.AzureCli, new SetupState.Unreadable()));
    }
}