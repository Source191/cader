using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.State;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.RegularExpressions;

namespace Source191.Cader.Infrastructure.Tests;

[SupportedOSPlatform("windows")]
public sealed class JsonFileStoreShould : IDisposable
{
    // The same noon as Core.Tests' Fixtures.Noon, which this project cannot reach.
    private static readonly DateTimeOffset Noon = new(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);

    private static readonly Guid SessionTabId = Guid.Parse("0b8d2a1c-9e3f-4b5a-8c7d-6e5f4a3b2c1d");
    private static readonly Guid OwnTabId = Guid.Parse("1c9e3f4b-5a8c-7d6e-5f4a-3b2c1d0b8d2a");

    private static readonly TabRegistration SessionTab = new(SessionTabId, new TabOwner.ForSession(SessionId.From("1a4d2d86-8e87-44fe-a9f7-61d47d481ae3")), TabPalette.Yellow, Noon, new TabClaim.Claimed(4242, Noon.AddSeconds(5)));
    private static readonly TabRegistration OwnTab = new(OwnTabId, TabOwner.Console, TabPalette.Green, Noon, new TabClaim.Claimed(5151, Noon.AddSeconds(1)));

    /// <summary>A session's tab file exactly as the store wrote it before ids were typed: the owner is the session id string.</summary>
    private const string SessionTabJson = """
        {
          "id": "0b8d2a1c-9e3f-4b5a-8c7d-6e5f4a3b2c1d",
          "sessionId": "1a4d2d86-8e87-44fe-a9f7-61d47d481ae3",
          "colour": {
            "name": "Yellow",
            "hex": "#FFB900"
          },
          "createdAt": "2026-10-23T12:00:00+00:00",
          "processId": 4242,
          "processStartedAt": "2026-10-23T12:00:05+00:00"
        }
        """;

    /// <summary>The console's own tab file exactly as the store writes it: the owner is the word console.</summary>
    private const string OwnTabJson = """
        {
          "id": "1c9e3f4b-5a8c-7d6e-5f4a-3b2c1d0b8d2a",
          "sessionId": "console",
          "colour": {
            "name": "Green",
            "hex": "#16C60C"
          },
          "createdAt": "2026-10-23T12:00:00+00:00",
          "processId": 5151,
          "processStartedAt": "2026-10-23T12:00:01+00:00"
        }
        """;

    /// <summary>A session's tab file as the store writes it before the tab's shell claims it: no process yet.</summary>
    private const string PendingTabJson = """
        {
          "id": "0b8d2a1c-9e3f-4b5a-8c7d-6e5f4a3b2c1d",
          "sessionId": "1a4d2d86-8e87-44fe-a9f7-61d47d481ae3",
          "colour": {
            "name": "Yellow",
            "hex": "#FFB900"
          },
          "createdAt": "2026-10-23T12:00:00+00:00",
          "processId": null,
          "processStartedAt": null
        }
        """;

    private static readonly TabRegistration PendingTab = SessionTab with { Claim = new TabClaim.Pending() };

    /// <summary>One file under created\ exactly as the store writes it: the object of one record.</summary>
    private const string CreatedRecordJson = """
        {
          "path": "C:\\Users\\me\\source\\repos\\Northwind.Orders-fix-123",
          "branch": "fix-123",
          "repository": "C:\\Users\\me\\source\\repos\\Northwind.Orders",
          "createdAt": "2026-10-23T12:00:00+00:00"
        }
        """;

    /// <summary>config.json exactly as the store wrote it before a missing file read as UserConfig.Missing: every member that has a value named, and none named null.</summary>
    private const string ConfigJson = """
        {
          "repositoryRoots": [
            "C:\\Users\\me\\source\\repos",
            "D:\\work"
          ],
          "defaultBase": "RemoteDefault",
          "worktreeRoot": "C:\\Users\\me\\source\\worktrees",
          "editor": {
            "preset": "VsCode"
          },
          "checkForUpdates": true,
          "defaultPlace": "NewWorktree",
          "diagnosticLog": false,
          "beforeBranching": "Fetch",
          "sessionsRefreshSeconds": 5,
          "worktreesRefreshSeconds": 15
        }
        """;

    private static readonly UserConfig SavedConfig = new([@"C:\Users\me\source\repos", @"D:\work"], WorktreeBase.RemoteDefault, @"C:\Users\me\source\worktrees", new EditorSetting("VsCode", Executable: null, Arguments: null), CheckForUpdates: true, DefaultPlace: LaunchMode.NewWorktree, DiagnosticLog: false, BeforeBranching: BeforeBranching.Fetch, SessionsRefreshSeconds: 5, WorktreesRefreshSeconds: 15);

    private readonly string folder = Path.Combine(Path.GetTempPath(), "test-state-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider clock = new(Noon);

    private JsonFileStore Store => new(folder, clock);

    [Fact]
    public async Task StartEmptyWhenTheFolderDoesNotExist()
    {
        (await Store.ReadTabsAsync()).ShouldBeEmpty();
        (await Store.ReadRecentRepositoriesAsync()).ShouldBeEmpty();
        (await Store.ReadCreatedWorktreesAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task RoundTripATabRegistration()
    {
        TabRegistration pending = TabRegistration.Pending(new TabOwner.ForSession(SessionId.From("session-1")), TabPalette.Yellow, Noon);
        TabRegistration claimed = pending.ClaimedBy(4242, Noon.AddSeconds(5));

        await Store.WriteTabAsync(claimed);

        (await Store.ReadTabsAsync()).Single().ShouldBe(claimed);
    }

    [Fact]
    public async Task RoundTripAJobOwnedTab()
    {
        TabRegistration pending = TabRegistration.Pending(new TabOwner.ForJob(JobId.From("1a4d2d86")), TabPalette.Yellow, Noon);

        await Store.WriteTabAsync(pending);

        (await File.ReadAllTextAsync(Path.Combine(folder, "tabs", $"{pending.Id:N}.json"), TestContext.Current.CancellationToken)).ShouldContain("\"sessionId\": \"job:1a4d2d86\"");
        (await Store.ReadTabsAsync()).Single().ShouldBe(pending);
    }

    [Fact]
    public async Task ReadTabFilesWrittenByTheCurrentVersion()
    {
        Directory.CreateDirectory(Path.Combine(folder, "tabs"));
        await File.WriteAllTextAsync(Path.Combine(folder, "tabs", "0b8d2a1c9e3f4b5a8c7d6e5f4a3b2c1d.json"), SessionTabJson, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(folder, "tabs", "1c9e3f4b5a8c7d6e5f4a3b2c1d0b8d2a.json"), OwnTabJson, TestContext.Current.CancellationToken);

        IReadOnlyList<TabRegistration> tabs = await Store.ReadTabsAsync();

        tabs.Single(tab => tab.Id == SessionTabId).ShouldBe(SessionTab);
        tabs.Single(tab => tab.Id == OwnTabId).ShouldBe(OwnTab);
    }

    [Fact]
    public async Task WriteTabFilesTheCurrentVersionCanRead()
    {
        await Store.WriteTabAsync(SessionTab);
        await Store.WriteTabAsync(OwnTab);

        (await File.ReadAllTextAsync(Path.Combine(folder, "tabs", $"{SessionTabId:N}.json"), TestContext.Current.CancellationToken)).ReplaceLineEndings("\n").ShouldBe(SessionTabJson.ReplaceLineEndings("\n"));
        (await File.ReadAllTextAsync(Path.Combine(folder, "tabs", $"{OwnTabId:N}.json"), TestContext.Current.CancellationToken)).ReplaceLineEndings("\n").ShouldBe(OwnTabJson.ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task ReadAPendingTabFileWrittenByTheCurrentVersion()
    {
        Directory.CreateDirectory(Path.Combine(folder, "tabs"));
        await File.WriteAllTextAsync(Path.Combine(folder, "tabs", "0b8d2a1c9e3f4b5a8c7d6e5f4a3b2c1d.json"), PendingTabJson, TestContext.Current.CancellationToken);

        TabRegistration read = (await Store.ReadTabsAsync()).Single();

        read.ShouldBe(PendingTab);
        read.Claim.ShouldBe(new TabClaim.Pending());
    }

    [Fact]
    public async Task ReadATabFileHoldingAProcessWithoutItsStartTimeAsPending()
    {
        Directory.CreateDirectory(Path.Combine(folder, "tabs"));
        await File.WriteAllTextAsync(Path.Combine(folder, "tabs", "0b8d2a1c9e3f4b5a8c7d6e5f4a3b2c1d.json"), PendingTabJson.Replace("\"processId\": null", "\"processId\": 4242", StringComparison.Ordinal), TestContext.Current.CancellationToken);

        (await Store.ReadTabsAsync()).Single().Claim.ShouldBe(new TabClaim.Pending());
    }

    [Fact]
    public async Task WriteTheTabFileItAlwaysHas()
    {
        await Store.WriteTabAsync(PendingTab);

        (await File.ReadAllTextAsync(Path.Combine(folder, "tabs", $"{SessionTabId:N}.json"), TestContext.Current.CancellationToken)).ReplaceLineEndings("\n").ShouldBe(PendingTabJson.ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task RemoveATabRegistration()
    {
        TabRegistration pending = TabRegistration.Pending(new TabOwner.ForSession(SessionId.From("session-1")), TabPalette.Yellow, Noon);
        await Store.WriteTabAsync(pending);

        await Store.RemoveTabAsync(pending.Id);

        (await Store.ReadTabsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task IgnoreACorruptTabFile()
    {
        TabRegistration pending = TabRegistration.Pending(new TabOwner.ForSession(SessionId.From("session-1")), TabPalette.Yellow, Noon);
        await Store.WriteTabAsync(pending);
        await File.WriteAllTextAsync(Path.Combine(folder, "tabs", "broken.json"), "{ not json", TestContext.Current.CancellationToken);

        (await Store.ReadTabsAsync()).Single().ShouldBe(pending);
    }

    [Fact]
    public async Task KeepRecentRepositoriesMostRecentFirstWithoutDuplicates()
    {
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A"));
        clock.Advance(TimeSpan.FromSeconds(1));
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\B"));
        clock.Advance(TimeSpan.FromSeconds(1));
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\a"));

        (await Store.ReadRecentRepositoriesAsync()).ShouldBe([FolderPath.From(@"C:\repos\a"), FolderPath.From(@"C:\repos\B")]);
    }

    [Fact]
    public async Task KeepOneEntryForEverySpellingOfAFolder()
    {
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A\"));
        clock.Advance(TimeSpan.FromSeconds(1));
        await Store.RecordRecentRepositoryAsync(FolderPath.From("C:/repos/A"));
        clock.Advance(TimeSpan.FromSeconds(1));
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"c:\repos\a"));

        Directory.EnumerateFiles(Path.Combine(folder, "recent")).Count().ShouldBe(1);
        (await Store.ReadRecentRepositoriesAsync()).ShouldBe([FolderPath.From(@"c:\repos\a")]);
    }

    [Fact]
    public async Task ReadDistinctFoldersNewestFirst()
    {
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A"));
        await File.WriteAllTextAsync(Path.Combine(folder, "recent", "another-name.json"), """{ "path": "c:\\repos\\a", "usedAt": "2099-01-01T00:00:00+00:00" }""", TestContext.Current.CancellationToken);

        IReadOnlyList<FolderPath> recent = await Store.ReadRecentRepositoriesAsync();

        recent.ShouldBe([FolderPath.From(@"c:\repos\a")]);
    }

    [Fact]
    public async Task SkipARecentFileHoldingARelativePath()
    {
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A"));
        await File.WriteAllTextAsync(Path.Combine(folder, "recent", "relative.json"), """{ "path": "repos\\B", "usedAt": "2027-01-01T00:00:00+00:00" }""", TestContext.Current.CancellationToken);

        (await Store.ReadRecentRepositoriesAsync()).ShouldBe([FolderPath.From(@"C:\repos\A")]);
    }

    [Fact]
    public async Task KeepOnlyTheTenMostRecentRepositories()
    {
        foreach (int index in Enumerable.Range(1, 12))
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            await Store.RecordRecentRepositoryAsync(FolderPath.From($@"C:\repos\R{index}"));
        }

        IReadOnlyList<FolderPath> recent = await Store.ReadRecentRepositoriesAsync();

        recent.Count.ShouldBe(10);
        recent[0].ShouldBe(FolderPath.From(@"C:\repos\R12"));
        Directory.EnumerateFiles(Path.Combine(folder, "recent")).Count().ShouldBe(10, "the two oldest records are deleted");
    }

    [Fact]
    public async Task KeepRecentRepositoriesWrittenByTwoWriters()
    {
        JsonFileStore console = Store;
        JsonFileStore here = new(folder, new FakeTimeProvider(Noon.AddSeconds(1)));

        await Task.WhenAll(console.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A")), here.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\B")));

        (await Store.ReadRecentRepositoriesAsync()).ShouldBe([FolderPath.From(@"C:\repos\B"), FolderPath.From(@"C:\repos\A")]);
    }

    [Fact]
    public async Task SkipARecordAnotherProcessIsStillWritingInsteadOfFailingTheRead()
    {
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A"));
        string lockedFile = Path.Combine(folder, "recent", "being-written.json");
        await using FileStream exclusive = new(lockedFile, FileMode.Create, FileAccess.Write, FileShare.None);

        IReadOnlyList<FolderPath> recent = await Store.ReadRecentRepositoriesAsync();
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\B"));

        recent.ShouldBe([FolderPath.From(@"C:\repos\A")]);
    }

    [Fact]
    public async Task WriteARecordWhileAnotherProcessHasItOpenForReading()
    {
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A"));
        string file = Directory.EnumerateFiles(Path.Combine(folder, "recent")).Single();
        await using FileStream reading = new(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        clock.Advance(TimeSpan.FromSeconds(1));

        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A"));
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\B"));

        (await Store.ReadRecentRepositoriesAsync()).ShouldBe([FolderPath.From(@"C:\repos\B"), FolderPath.From(@"C:\repos\A")]);
    }

    [Fact]
    public async Task LeaveNoTemporaryFileBehind()
    {
        await Store.WriteConfigAsync(SavedConfig);
        await Store.WriteConfigAsync(SavedConfig with { CheckForUpdates = false });
        await Store.WriteTabAsync(SessionTab);
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A"));
        await Store.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Noon, new NewestRelease.None()));
        await Store.WriteLastRunAsync(ReleaseVersion.From("0.21.0"));

        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).ShouldAllBe(file => file.EndsWith(".json", StringComparison.Ordinal));
    }

    [Fact]
    public async Task KeepTheOldFileAndNoTemporaryWhenTheReplaceIsRefused()
    {
        await Store.WriteConfigAsync(SavedConfig);
        await using FileStream holding = new(Path.Combine(folder, "config.json"), FileMode.Open, FileAccess.Read, FileShare.Read);

        await Should.ThrowAsync<IOException>(() => Store.WriteConfigAsync(SavedConfig with { CheckForUpdates = false }));

        await holding.DisposeAsync();
        (await Store.ReadConfigAsync()).ShouldBe(SavedConfig);
        Directory.GetFiles(folder).Select(Path.GetFileName).ShouldBe(["config.json"]);
    }

    [Theory]
    [InlineData("""{ "repositoryRoots": ["C:\\Users\\me\\source\\repos" "D:\\work"] }""")]
    [InlineData("""{ "repositoryRoots": ["D:\\work"], "defaultBase": 7 }""")]
    [InlineData("""{ "repositoryRoots": ["D:\\work"], "repositoryRoots": ["E:\\other"] }""")]
    public async Task RefuseToWriteOverAConfigItCannotRead(string json)
    {
        string file = Path.Combine(folder, "config.json");
        await WriteRawAsync("config.json", json);

        IOException refusal = await Should.ThrowAsync<IOException>(() => Store.WriteConfigAsync(SavedConfig with { CheckForUpdates = false }));

        refusal.Message.ShouldBe($"Cader will not save over {file}: it could not be read. Fix or remove it, then save again.");
        (await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken)).ShouldBe(json);
        Directory.GetFiles(folder).Select(Path.GetFileName).ShouldBe(["config.json"]);
    }

    [Fact]
    public async Task RefuseToWriteOverAConfigItIsNotAllowedToRead()
    {
        await Store.WriteConfigAsync(SavedConfig);
        FileInfo file = new(Path.Combine(folder, "config.json"));
        SecurityIdentifier user = WindowsIdentity.GetCurrent().User!;
        FileSystemAccessRule deny = new(user, FileSystemRights.ReadData, AccessControlType.Deny);
        FileSecurity security = file.GetAccessControl();
        security.AddAccessRule(deny);
        file.SetAccessControl(security);

        try
        {
            await Should.ThrowAsync<IOException>(() => Store.WriteConfigAsync(SavedConfig with { CheckForUpdates = false }));
        }
        finally
        {
            security.RemoveAccessRule(deny);
            file.SetAccessControl(security);
        }

        (await Store.ReadConfigAsync()).ShouldBe(SavedConfig);
    }

    [Fact]
    public async Task ReadAFileItIsNotAllowedToOpenAsAbsent()
    {
        await Store.WriteConfigAsync(SavedConfig);
        FileInfo file = new(Path.Combine(folder, "config.json"));
        SecurityIdentifier user = WindowsIdentity.GetCurrent().User!;
        FileSystemAccessRule deny = new(user, FileSystemRights.ReadData, AccessControlType.Deny);
        FileSecurity security = file.GetAccessControl();
        security.AddAccessRule(deny);
        file.SetAccessControl(security);

        try
        {
            (await Store.ReadConfigAsync()).ShouldBe(UserConfig.Missing);
            (await Store.ConfigUnreadableAsync()).ShouldBeTrue();
        }
        finally
        {
            security.RemoveAccessRule(deny);
            file.SetAccessControl(security);
        }
    }

    [Fact]
    public async Task ReadAConfigHoldingANumberForTheBaseAsMissing()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), """{ "repositoryRoots": ["D:\\work"], "defaultBase": 7 }""", TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).ShouldBe(UserConfig.Missing);
    }

    [Fact]
    public async Task ReadAConfigHoldingANumberForThePlaceAsMissing()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), """{ "repositoryRoots": ["D:\\work"], "defaultPlace": 7 }""", TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).ShouldBe(UserConfig.Missing);
    }

    [Theory]
    [InlineData("\"Rebase\"")]
    [InlineData("7")]
    public async Task ReadAConfigHoldingAnUnknownBeforeBranchingAsMissing(string value)
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), $$"""{ "repositoryRoots": ["D:\\work"], "beforeBranching": {{value}} }""", TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).ShouldBe(UserConfig.Missing);
    }

    [Fact]
    public async Task ReadAndWriteBeforeBranchingByName()
    {
        UserConfig saved = new([@"C:\repos"], WorktreeBase.RemoteDefault, @"C:\worktrees", new EditorSetting("VsCode", Executable: null, Arguments: null), BeforeBranching: BeforeBranching.Pull);

        await Store.WriteConfigAsync(saved);

        (await Store.ReadConfigAsync()).ShouldBe(saved);
        (await File.ReadAllTextAsync(Path.Combine(folder, "config.json"), TestContext.Current.CancellationToken)).ShouldContain("\"beforeBranching\": \"Pull\"");
    }

    [Fact]
    public async Task ReadAConfigHoldingTextForTheDiagnosticLogAsMissing()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), """{ "repositoryRoots": ["D:\\work"], "diagnosticLog": "yes" }""", TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).ShouldBe(UserConfig.Missing);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReadAndWriteThePowerShellProfileByName(bool run)
    {
        UserConfig saved = new([@"C:\repos"], WorktreeBase.RemoteDefault, @"C:\worktrees", new EditorSetting("VsCode", Executable: null, Arguments: null), RunPowerShellProfile: run);

        await Store.WriteConfigAsync(saved);

        (await Store.ReadConfigAsync()).ShouldBe(saved);
        (await File.ReadAllTextAsync(Path.Combine(folder, "config.json"), TestContext.Current.CancellationToken)).ShouldContain($"\"runPowerShellProfile\": {(run ? "true" : "false")}");
    }

    [Fact]
    public async Task ReadAConfigHoldingTextForThePowerShellProfileAsMissing()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), """{ "repositoryRoots": ["D:\\work"], "runPowerShellProfile": "yes" }""", TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).ShouldBe(UserConfig.Missing);
        (await Store.ConfigUnreadableAsync()).ShouldBeTrue();
    }

    [Fact]
    public async Task SayAMissingConfigIsNotUnreadable()
    {
        (await Store.ConfigUnreadableAsync()).ShouldBeFalse();
    }

    [Fact]
    public async Task SayAGoodConfigIsNotUnreadable()
    {
        await Store.WriteConfigAsync(SavedConfig);

        (await Store.ConfigUnreadableAsync()).ShouldBeFalse();
    }

    [Fact]
    public async Task SayAConfigThatIsNotJsonIsUnreadable()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), "{ not json", TestContext.Current.CancellationToken);

        (await Store.ConfigUnreadableAsync()).ShouldBeTrue();
    }

    [Fact]
    public async Task ReadAConfigHoldingTextForARefreshIntervalAsMissing()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), """{ "repositoryRoots": ["D:\\work"], "sessionsRefreshSeconds": "fast" }""", TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).ShouldBe(UserConfig.Missing);
    }

    [Fact]
    public async Task KeepOneDescriptionForEachJob()
    {
        DescribedSession first = new(JobId.From("81cdb0f9"), SessionDescription.From("Chase the stock import"), Noon);
        DescribedSession second = new(JobId.From("0a1b2c3d"), SessionDescription.From("Another"), Noon);
        await Store.WriteDescriptionAsync(first with { Description = SessionDescription.From("Before") });
        await Store.WriteDescriptionAsync(second);
        await Store.WriteDescriptionAsync(first);

        (await Store.ReadDescriptionsAsync()).ShouldBe([first, second], ignoreOrder: true);

        await Store.ForgetDescriptionAsync(first.Job);
        await Store.ForgetDescriptionAsync(first.Job);

        (await Store.ReadDescriptionsAsync()).ShouldBe([second]);
    }

    [Fact]
    public async Task KeepWhenADescribedSessionWasListedApartFromItsDescription()
    {
        DescribedSession described = new(JobId.From("81cdb0f9"), SessionDescription.From("Chase the stock import"), Noon);
        DescriptionListing listing = new(described.Job, Noon.AddDays(2), Missed: true);
        await Store.WriteDescriptionAsync(described);

        await Store.RecordListingAsync(listing);

        (await Store.ReadDescriptionsAsync()).ShouldBe([described]);
        (await Store.ReadListingsAsync()).ShouldBe([listing]);

        await Store.ForgetDescriptionAsync(described.Job);

        (await Store.ReadDescriptionsAsync()).ShouldBeEmpty();
        (await Store.ReadListingsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task KeepDescriptionsTwoProcessesSaveAtOnce()
    {
        DescribedSession first = new(JobId.From("81cdb0f9"), SessionDescription.From("Chase the stock import"), Noon);
        DescribedSession second = new(JobId.From("0a1b2c3d"), SessionDescription.From("Another"), Noon);
        JsonFileStore here = Store;

        await Task.WhenAll(Store.WriteDescriptionAsync(first), here.WriteDescriptionAsync(second));

        (await Store.ReadDescriptionsAsync()).ShouldBe([first, second], ignoreOrder: true);
    }

    [Fact]
    public async Task LeaveOutADescriptionThatCannotBeReadAndTheEarlierVersionsFolder()
    {
        string described = Directory.CreateDirectory(Path.Combine(folder, "session-descriptions")).FullName;
        string earlier = Directory.CreateDirectory(Path.Combine(folder, "descriptions")).FullName;
        await File.WriteAllTextAsync(Path.Combine(described, "one.json"), "{ not json", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(described, "two.json"), """{"job":"nonsense","text":"Chase it","lastListed":"2026-11-30T12:00:00+00:00"}""", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(described, "three.json"), """{"job":"81cdb0f9","text":" ","lastListed":"2026-11-30T12:00:00+00:00"}""", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(earlier, "81cdb0f9.json"), """{"job":"81cdb0f9","text":"Old","lastListed":"2026-11-30T12:00:00+00:00"}""", TestContext.Current.CancellationToken);

        (await Store.ReadDescriptionsAsync()).ShouldBeEmpty();
        File.Exists(Path.Combine(earlier, "81cdb0f9.json")).ShouldBeTrue();
    }

    [Fact]
    public async Task LeaveOutOfTheConfigWhatHasNoValue()
    {
        UserConfig saved = new([@"C:\repos"], WorktreeRoot: @"C:\worktrees", Editor: new EditorSetting("VsCode", Executable: null, Arguments: null));

        await Store.WriteConfigAsync(saved);

        (await Store.ReadConfigAsync()).ShouldBe(saved);
        string written = await File.ReadAllTextAsync(Path.Combine(folder, "config.json"), TestContext.Current.CancellationToken);
        written.ShouldNotContain("null");
        written.ShouldNotContain("sessionsRefreshSeconds");
    }

    [Fact]
    public async Task ReadAConfigThatNamesEveryMemberAsNull()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), """{ "repositoryRoots": ["D:\\work"], "defaultBase": null, "editor": { "preset": "VsCode", "executable": null, "arguments": null }, "sessionsRefreshSeconds": null }""", TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).ShouldBe(new UserConfig([@"D:\work"], Editor: new EditorSetting("VsCode", Executable: null, Arguments: null)));
    }

    [Fact]
    public async Task WriteTheRefreshIntervalsByName()
    {
        UserConfig saved = new([@"C:\repos"], WorktreeBase.RemoteDefault, @"C:\worktrees", new EditorSetting("VsCode", Executable: null, Arguments: null), SessionsRefreshSeconds: 30, WorktreesRefreshSeconds: 0);

        await Store.WriteConfigAsync(saved);

        (await Store.ReadConfigAsync()).ShouldBe(saved);
        string written = await File.ReadAllTextAsync(Path.Combine(folder, "config.json"), TestContext.Current.CancellationToken);
        written.ShouldContain("\"sessionsRefreshSeconds\": 30");
        written.ShouldContain("\"worktreesRefreshSeconds\": 0");
    }

    [Fact]
    public async Task WriteTheDiagnosticLogTurnedOn()
    {
        UserConfig saved = new([@"C:\repos"], WorktreeBase.RemoteDefault, @"C:\worktrees", new EditorSetting("VsCode", Executable: null, Arguments: null), DiagnosticLog: true);

        await Store.WriteConfigAsync(saved);

        (await Store.ReadConfigAsync()).ShouldBe(saved);
        (await File.ReadAllTextAsync(Path.Combine(folder, "config.json"), TestContext.Current.CancellationToken)).ShouldContain("\"diagnosticLog\": true");
    }

    [Fact]
    public async Task TreatAHalfWrittenRecordAsAbsentUntilItIsFinished()
    {
        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A"));
        await File.WriteAllTextAsync(Path.Combine(folder, "recent", "half.json"), """{ "path": "C:\\repos\\Half", "usedA""", TestContext.Current.CancellationToken);

        (await Store.ReadRecentRepositoriesAsync()).ShouldBe([FolderPath.From(@"C:\repos\A")]);
    }

    [Fact]
    public async Task ImportTheLegacyRecentFile()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "recent.json"), """["C:\\repos\\Newest", "C:\\repos\\Older"]""", TestContext.Current.CancellationToken);

        IReadOnlyList<FolderPath> recent = await Store.ReadRecentRepositoriesAsync();
        recent.ShouldBe([FolderPath.From(@"C:\repos\Newest"), FolderPath.From(@"C:\repos\Older")]);
        File.Exists(Path.Combine(folder, "recent.json")).ShouldBeFalse();
    }

    [Fact]
    public async Task LeaveOldDescriptionFilesUntouched()
    {
        Directory.CreateDirectory(Path.Combine(folder, "descriptions"));
        string descriptionFile = Path.Combine(folder, "descriptions", "old.json");
        string sessionsFile = Path.Combine(folder, "sessions.json");
        await File.WriteAllTextAsync(descriptionFile, """{ "sessionId": "session-1", "description": "Replace the login page" }""", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(sessionsFile, """{ "session-1": "Replace the login page" }""", TestContext.Current.CancellationToken);
        byte[] descriptionBytes = await File.ReadAllBytesAsync(descriptionFile, TestContext.Current.CancellationToken);
        byte[] sessionsBytes = await File.ReadAllBytesAsync(sessionsFile, TestContext.Current.CancellationToken);

        await Store.RecordRecentRepositoryAsync(FolderPath.From(@"C:\repos\A"));
        await Store.ReadRecentRepositoriesAsync();
        await Store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(@"C:\repos\A-fix"), BranchName.From("fix"), FolderPath.From(@"C:\repos\A"), Noon));
        await Store.ReadCreatedWorktreesAsync();

        (await File.ReadAllBytesAsync(descriptionFile, TestContext.Current.CancellationToken)).ShouldBe(descriptionBytes);
        (await File.ReadAllBytesAsync(sessionsFile, TestContext.Current.CancellationToken)).ShouldBe(sessionsBytes);
    }

    [Fact]
    public async Task RoundTripCreatedWorktreesAndForgetOne()
    {
        CreatedWorktree first = new(FolderPath.From(@"C:\repos\A-fix"), BranchName.From("fix"), FolderPath.From(@"C:\repos\A"), Noon);
        CreatedWorktree second = new(FolderPath.From(@"C:\repos\B-feat"), BranchName.From("feat"), FolderPath.From(@"C:\repos\B"), Noon);
        await Store.RecordCreatedWorktreeAsync(first);
        await Store.RecordCreatedWorktreeAsync(second);

        await Store.ForgetCreatedWorktreeAsync(first.Path);

        (await Store.ReadCreatedWorktreesAsync()).ShouldBe([second]);
    }

    [Fact]
    public async Task KeepCreatedWorktreesWrittenByTwoWriters()
    {
        JsonFileStore console = Store;
        JsonFileStore here = new(folder, new FakeTimeProvider(Noon.AddSeconds(1)));
        CreatedWorktree first = new(FolderPath.From(@"C:\repos\A-fix"), BranchName.From("fix"), FolderPath.From(@"C:\repos\A"), Noon);
        CreatedWorktree second = new(FolderPath.From(@"C:\repos\B-feat"), BranchName.From("feat"), FolderPath.From(@"C:\repos\B"), Noon);

        await Task.WhenAll(console.RecordCreatedWorktreeAsync(first), here.RecordCreatedWorktreeAsync(second));

        (await Store.ReadCreatedWorktreesAsync()).ShouldBe([first, second], ignoreOrder: true);
        Directory.EnumerateFiles(Path.Combine(folder, "created")).Count().ShouldBe(2);
    }

    [Fact]
    public async Task ReplaceACreatedWorktreeRecordedUnderAnotherSpelling()
    {
        CreatedWorktree first = new(FolderPath.From(@"C:\repos\A-fix"), BranchName.From("fix"), FolderPath.From(@"C:\repos\A"), Noon);
        CreatedWorktree later = new(FolderPath.From(@"c:\repos\a-fix"), BranchName.From("fix"), FolderPath.From(@"C:\repos\A"), Noon.AddHours(1));

        await Store.RecordCreatedWorktreeAsync(first);
        await Store.RecordCreatedWorktreeAsync(later);

        (await Store.ReadCreatedWorktreesAsync()).ShouldBe([later]);
    }

    [Fact]
    public async Task ForgetACreatedWorktreeWhileAnotherProcessRecordsOne()
    {
        CreatedWorktree forgotten = new(FolderPath.From(@"C:\repos\A-fix"), BranchName.From("fix"), FolderPath.From(@"C:\repos\A"), Noon);
        CreatedWorktree recorded = new(FolderPath.From(@"C:\repos\B-feat"), BranchName.From("feat"), FolderPath.From(@"C:\repos\B"), Noon);
        await Store.RecordCreatedWorktreeAsync(forgotten);
        JsonFileStore here = new(folder, clock);

        await Task.WhenAll(Store.ForgetCreatedWorktreeAsync(forgotten.Path), here.RecordCreatedWorktreeAsync(recorded));

        (await Store.ReadCreatedWorktreesAsync()).ShouldBe([recorded]);
    }

    [Fact]
    public async Task IgnoreTheLegacyCreatedFile()
    {
        Directory.CreateDirectory(folder);
        string legacy = Path.Combine(folder, "created.json");
        await File.WriteAllTextAsync(legacy, """[{ "path": "C:\\Users\\me\\source\\repos\\Northwind.Orders-fix-123", "branch": "fix-123", "repository": "C:\\Users\\me\\source\\repos\\Northwind.Orders", "createdAt": "2026-10-23T12:00:00+00:00" }]""", TestContext.Current.CancellationToken);

        (await Store.ReadCreatedWorktreesAsync()).ShouldBeEmpty();
        File.Exists(legacy).ShouldBeTrue();
    }

    [Fact]
    public async Task WriteACreatedWorktreeFileTheCurrentVersionCanRead()
    {
        await Store.RecordCreatedWorktreeAsync(new CreatedWorktree(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders-fix-123"), BranchName.From("fix-123"), FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders"), Noon));

        string written = await File.ReadAllTextAsync(Directory.EnumerateFiles(Path.Combine(folder, "created")).Single(), TestContext.Current.CancellationToken);

        written.ReplaceLineEndings("\n").ShouldBe(CreatedRecordJson.ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task TreatACreatedFileHoldingARelativePathAsCorrupt()
    {
        CreatedWorktree good = new(FolderPath.From(@"C:\repos\A-fix"), BranchName.From("fix"), FolderPath.From(@"C:\repos\A"), Noon);
        await Store.RecordCreatedWorktreeAsync(good);
        await File.WriteAllTextAsync(Path.Combine(folder, "created", "relative.json"), CreatedRecordJson.Replace(@"C:\\Users\\me\\source\\repos\\Northwind.Orders-fix-123", @"Northwind.Orders-fix-123", StringComparison.Ordinal), TestContext.Current.CancellationToken);

        (await Store.ReadCreatedWorktreesAsync()).ShouldBe([good]);
    }

    [Fact]
    public async Task RoundTripTheConfiguration()
    {
        UserConfig saved = new([@"C:\repos", @"D:\work"], WorktreeBase.Head, @"D:\worktrees", new EditorSetting("Custom", @"C:\Tools\subl.exe", ["-n", "{folder}"]));

        await Store.WriteConfigAsync(saved);

        (await Store.ReadConfigAsync()).ShouldBe(saved);
    }

    [Fact]
    public async Task ReadAnEarlierConfigWithoutTheNewProperties()
    {
        Directory.CreateDirectory(folder);
        string configFile = Path.Combine(folder, "config.json");
        await File.WriteAllTextAsync(configFile, """{ "repositoryRoots": ["D:\\work"], "defaultBase": "Head" }""", TestContext.Current.CancellationToken);

        UserConfig read = (await Store.ReadConfigAsync());

        read.ShouldBe(new UserConfig([@"D:\work"], WorktreeBase.Head, WorktreeRoot: null, Editor: null));
    }

    [Fact]
    public async Task WriteCheckForUpdates()
    {
        UserConfig saved = new([@"C:\repos"], WorktreeBase.RemoteDefault, @"C:\worktrees", new EditorSetting("VsCode", Executable: null, Arguments: null), CheckForUpdates: false);

        await Store.WriteConfigAsync(saved);

        (await Store.ReadConfigAsync()).ShouldBe(saved);
        (await File.ReadAllTextAsync(Path.Combine(folder, "config.json"), TestContext.Current.CancellationToken)).ShouldContain("\"checkForUpdates\": false");
    }

    [Fact]
    public async Task ReadAConfigWithoutABaseAsHavingNone()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), """{ "repositoryRoots": ["D:\\work"] }""", TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).DefaultBase.ShouldBeNull();
    }

    [Fact]
    public async Task ReadAndWriteTheWorktreeBaseAsAnEnum()
    {
        Directory.CreateDirectory(folder);
        string configFile = Path.Combine(folder, "config.json");
        await File.WriteAllTextAsync(configFile, """{ "repositoryRoots": ["C:\\repos"], "defaultBase": "Head" }""", TestContext.Current.CancellationToken);

        UserConfig read = (await Store.ReadConfigAsync());
        await Store.WriteConfigAsync(read);

        read.DefaultBase.ShouldBe(WorktreeBase.Head);
        (await File.ReadAllTextAsync(configFile, TestContext.Current.CancellationToken)).ShouldContain("\"Head\"");
    }

    [Fact]
    public async Task ReadAndWriteTheDefaultPlaceByName()
    {
        Directory.CreateDirectory(folder);
        string configFile = Path.Combine(folder, "config.json");
        await File.WriteAllTextAsync(configFile, """{ "repositoryRoots": ["C:\\repos"], "defaultPlace": "CurrentBranch" }""", TestContext.Current.CancellationToken);

        UserConfig read = (await Store.ReadConfigAsync());
        await Store.WriteConfigAsync(read);

        read.DefaultPlace.ShouldBe(LaunchMode.CurrentBranch);
        (await File.ReadAllTextAsync(configFile, TestContext.Current.CancellationToken)).ShouldContain("\"defaultPlace\": \"CurrentBranch\"");
    }

    [Fact]
    public async Task ReadAConfigWithoutAPlaceAsHavingNone()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), """{ "repositoryRoots": ["D:\\work"] }""", TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).DefaultPlace.ShouldBeNull();
    }

    [Fact]
    public async Task NameTheSettingsFileItWrites()
    {
        await Store.WriteConfigAsync(new UserConfig([@"C:\repos"], WorktreeBase.RemoteDefault, @"C:\worktrees", new EditorSetting("VsCode", Executable: null, Arguments: null)));

        Store.ConfigFile.ShouldBe(Path.Combine(folder, "config.json"));
        File.Exists(Store.ConfigFile).ShouldBeTrue();
    }

    [Fact]
    public async Task WriteTheEditorAsAPresetObject()
    {
        await Store.WriteConfigAsync(new UserConfig([@"C:\repos"], WorktreeBase.RemoteDefault, @"C:\worktrees", new EditorSetting("VsCode", Executable: null, Arguments: null)));

        string written = await File.ReadAllTextAsync(Path.Combine(folder, "config.json"), TestContext.Current.CancellationToken);

        written.ShouldContain("\"repositoryRoots\"");
        written.ShouldContain("\"worktreeRoot\": \"C:\\\\worktrees\"");
        written.ShouldContain("\"defaultBase\": \"RemoteDefault\"");
        written.ShouldContain("\"editor\": {");
        written.ShouldContain("\"preset\": \"VsCode\"");
    }

    [Fact]
    public async Task WriteACustomEditorWithItsArgumentList()
    {
        await Store.WriteConfigAsync(new UserConfig([@"C:\repos"], WorktreeBase.RemoteDefault, @"C:\worktrees", new EditorSetting("Custom", @"C:\Tools\subl.exe", ["-n", "{folder}"])));

        string written = await File.ReadAllTextAsync(Path.Combine(folder, "config.json"), TestContext.Current.CancellationToken);

        written.ShouldContain("\"executable\": \"C:\\\\Tools\\\\subl.exe\"");
        written.ShouldContain("\"arguments\": [");
        written.ShouldContain("\"{folder}\"");
    }

    [Fact]
    public async Task ReadAMissingOrCorruptConfigAsMissing()
    {
        (await Store.ReadConfigAsync()).ShouldBe(UserConfig.Missing);

        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), "nope", TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).ShouldBe(UserConfig.Missing);
    }

    [Fact]
    public async Task ReadAConfigFileWrittenByThePreviousVersion()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "config.json"), ConfigJson, TestContext.Current.CancellationToken);

        (await Store.ReadConfigAsync()).ShouldBe(SavedConfig);
    }

    [Fact]
    public async Task WriteTheConfigFileAsBefore()
    {
        await Store.WriteConfigAsync(SavedConfig);

        string written = await File.ReadAllTextAsync(Path.Combine(folder, "config.json"), TestContext.Current.CancellationToken);

        written.ReplaceLineEndings("\n").ShouldBe(ConfigJson.ReplaceLineEndings("\n"));
    }

    /// <summary>The newest member's JSON in update-check.json and the release it stands for.</summary>
    public static TheoryData<string, NewestRelease> RecordedNewest => new()
    {
        { "\"0.10.0\"", new NewestRelease.Found(ReleaseVersion.From("0.10.0")) },
        { "null", new NewestRelease.None() },
        { "\"rubbish\"", new NewestRelease.Unreadable("rubbish") },
    };

    [Theory]
    [MemberData(nameof(RecordedNewest))]
    public async Task ReadAnUpdateCheckFileWrittenByThePreviousVersion(string newestJson, NewestRelease newest)
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "update-check.json"), UpdateCheckJson(newestJson), TestContext.Current.CancellationToken);

        (await Store.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Checked(Noon, newest));
    }

    [Theory]
    [MemberData(nameof(RecordedNewest))]
    public async Task WriteTheUpdateCheckFileAsBefore(string newestJson, NewestRelease newest)
    {
        await Store.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Noon, newest));

        string written = await File.ReadAllTextAsync(Path.Combine(folder, "update-check.json"), TestContext.Current.CancellationToken);

        written.ReplaceLineEndings("\n").ShouldBe(UpdateCheckJson(newestJson).ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task RoundTripTheUpdateCheckRecord()
    {
        UpdateCheckRecord.Checked record = new(Noon, new NewestRelease.Found(ReleaseVersion.From("0.10.0")));

        await Store.WriteUpdateCheckAsync(record);

        (await Store.ReadUpdateCheckAsync()).ShouldBe(record);
        File.Exists(Path.Combine(folder, "update-check.json")).ShouldBeTrue();
    }

    [Fact]
    public async Task KeepTheNewestReleasesNotes()
    {
        ReleaseNotes.TryParse("## 0.21.0\n### Added\n- A key that opens the Northwind order (#171)", out ReleaseNotes? notes).ShouldBeTrue();
        UpdateCheckRecord.Checked record = new(Noon, new NewestRelease.Found(ReleaseVersion.From("0.21.0")), notes);

        await Store.WriteUpdateCheckAsync(record);

        UpdateCheckRecord.Checked read = (await Store.ReadUpdateCheckAsync()).ShouldBeOfType<UpdateCheckRecord.Checked>();
        read.ShouldBe(record);
        read.NewestNotes.Sections.Single().Entries.Single().Text.ShouldBe("A key that opens the Northwind order (#171)");
    }

    [Theory]
    [InlineData("## Unreleased\n### Added\n- A filter for suppliers (#180)\n## 0.21.0\n### Added\n- A key that opens the Northwind order (#171)")]
    [InlineData("## Unreleased\r\n### Added\r\n- A filter for suppliers (#180)\r\n")]
    public async Task KeepTheUnreleasedEntriesOfRecordedNotes(string changelog)
    {
        ReleaseNotes.TryParse(changelog, out ReleaseNotes? notes).ShouldBeTrue();
        UpdateCheckRecord.Checked record = new(Noon, new NewestRelease.Found(ReleaseVersion.From("0.22.0-preview.73")), notes);

        await Store.WriteUpdateCheckAsync(record);

        UpdateCheckRecord.Checked read = (await Store.ReadUpdateCheckAsync()).ShouldBeOfType<UpdateCheckRecord.Checked>();
        read.ShouldBe(record);
        read.NewestNotes.Unreleased.ShouldBe([new ReleaseEntry(ChangeKind.Added, "A filter for suppliers (#180)")]);
    }

    [Fact]
    public async Task ReadAnUpdateCheckFileWithoutNotesAsHavingNone()
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "update-check.json"), UpdateCheckJson("\"0.21.0\""), TestContext.Current.CancellationToken);

        UpdateCheckRecord.Checked read = (await Store.ReadUpdateCheckAsync()).ShouldBeOfType<UpdateCheckRecord.Checked>();

        read.NewestNotes.ShouldBe(ReleaseNotes.None);
    }

    [Fact]
    public async Task ReadNotesThatAreNotAChangelogAsNone()
    {
        Directory.CreateDirectory(folder);
        string json = """
            {
              "checkedAt": "2026-10-23T12:00:00+00:00",
              "newest": "0.21.0",
              "notes": "Release notes: https://github.com/Source191/cader/releases/tag/v0.21.0"
            }
            """;
        await File.WriteAllTextAsync(Path.Combine(folder, "update-check.json"), json, TestContext.Current.CancellationToken);

        UpdateCheckRecord.Checked read = (await Store.ReadUpdateCheckAsync()).ShouldBeOfType<UpdateCheckRecord.Checked>();

        read.NewestNotes.ShouldBe(ReleaseNotes.None);
    }

    [Fact]
    public async Task RecordTheLastVersionRun()
    {
        (await Store.ReadLastRunAsync()).ShouldBe(new LastRun.Never());

        await Store.WriteLastRunAsync(ReleaseVersion.From("0.21.0"));

        (await Store.ReadLastRunAsync()).ShouldBe(new LastRun.Ran(ReleaseVersion.From("0.21.0")));
        string written = await File.ReadAllTextAsync(Path.Combine(folder, "last-run.json"), TestContext.Current.CancellationToken);
        written.ReplaceLineEndings("\n").ShouldBe("{\n  \"version\": \"0.21.0\"\n}");
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{ \"version\": \"rubbish\" }")]
    [InlineData("{ \"version\": null }")]
    [InlineData("{}")]
    public async Task ReadAnUnreadableLastRunAsNever(string json)
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "last-run.json"), json, TestContext.Current.CancellationToken);

        (await Store.ReadLastRunAsync()).ShouldBe(new LastRun.Never());
    }

    [Fact]
    public async Task RoundTripTheClaudeVersionRecord()
    {
        ClaudeVersionRecord.Remembered record = new(new FileStamp(241_172_480, Noon.AddDays(-3)), "2.1.330");
        (await Store.ReadClaudeVersionAsync()).ShouldBe(new ClaudeVersionRecord.None());

        await Store.WriteClaudeVersionAsync(record);

        (await Store.ReadClaudeVersionAsync()).ShouldBe(record);
        string written = await File.ReadAllTextAsync(Path.Combine(folder, "claude-version.json"), TestContext.Current.CancellationToken);
        written.ReplaceLineEndings("\n").ShouldBe("{\n  \"length\": 241172480,\n  \"lastWrite\": \"2026-10-20T12:00:00+00:00\",\n  \"version\": \"2.1.330\"\n}");
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{ \"length\": 241172480, \"lastWrite\": \"2026-10-20T12:00:00+00:00\" }")]
    [InlineData("{ \"length\": 241172480, \"version\": \"2.1.330\" }")]
    [InlineData("{ \"lastWrite\": \"2026-10-20T12:00:00+00:00\", \"version\": \"2.1.330\" }")]
    [InlineData("{ \"length\": 241172480, \"lastWrite\": \"2026-10-20T12:00:00+00:00\", \"version\": null }")]
    [InlineData("{ \"length\": 241172480, \"lastWrite\": \"2026-10-20T12:00:00+00:00\", \"version\": \"rubbish\" }")]
    public async Task ReadAVersionRecordMissingAValueAsCorrupt(string json)
    {
        await WriteRawAsync("claude-version.json", json);

        (await Store.ReadClaudeVersionAsync()).ShouldBe(new ClaudeVersionRecord.None());
    }

    [Fact]
    public async Task ReadAMissingOrCorruptUpdateCheckAsNever()
    {
        (await Store.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Never());

        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "update-check.json"), "{ not json", TestContext.Current.CancellationToken);

        (await Store.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Never());
    }

    [Fact]
    public async Task ReadAnEditorNamingOnlyItsPreset()
    {
        await WriteRawAsync("config.json", """{ "editor": { "preset": "Rider" } }""");

        UserConfig read = await Store.ReadConfigAsync();

        read.ShouldBe(new UserConfig(RepositoryRoots: null, DefaultBase: null, WorktreeRoot: null, new EditorSetting("Rider", Executable: null, Arguments: null)));
    }

    [Fact]
    public async Task SkipACreatedWorktreeWithoutABranch()
    {
        await WriteRawAsync(@"created\full.json", CreatedRecordJson);
        await WriteRawAsync(@"created\no-branch.json", CreatedRecordWith(branch: null));

        (await Store.ReadCreatedWorktreesAsync()).Select(worktree => worktree.Path.Value).ShouldBe([@"C:\Users\me\source\repos\Northwind.Orders-fix-123"]);
    }

    [Fact]
    public async Task SkipACreatedWorktreeWhoseBranchIsNull()
    {
        await WriteRawAsync(@"created\full.json", CreatedRecordJson);
        await WriteRawAsync(@"created\null-branch.json", CreatedRecordWith(branch: "null"));

        (await Store.ReadCreatedWorktreesAsync()).Select(worktree => worktree.Path.Value).ShouldBe([@"C:\Users\me\source\repos\Northwind.Orders-fix-123"]);
    }

    [Fact]
    public async Task SkipATabFileWithoutAColour()
    {
        await WriteRawAsync(@"tabs\full.json", SessionTabJson);
        await WriteRawAsync(@"tabs\no-colour.json", Regex.Replace(OwnTabJson, "\"colour\": \\{[^}]*\\},\\s*", string.Empty));

        (await Store.ReadTabsAsync()).ShouldBe([SessionTab]);
    }

    [Fact]
    public async Task SkipATabFileWhoseOwnerIsNull()
    {
        await WriteRawAsync(@"tabs\full.json", SessionTabJson);
        await WriteRawAsync(@"tabs\null-owner.json", OwnTabJson.Replace("\"sessionId\": \"console\"", "\"sessionId\": null", StringComparison.Ordinal));

        (await Store.ReadTabsAsync()).ShouldBe([SessionTab]);
    }

    [Fact]
    public async Task SkipARecentRepositoryWhosePathIsNull()
    {
        await WriteRawAsync(@"recent\full.json", """{ "path": "C:\\Users\\me\\source\\repos\\Northwind.Billing", "usedAt": "2026-10-23T12:00:00+00:00" }""");
        await WriteRawAsync(@"recent\null-path.json", """{ "path": null, "usedAt": "2027-01-01T00:00:00+00:00" }""");

        (await Store.ReadRecentRepositoriesAsync()).ShouldBe([FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing")]);
    }

    [Fact]
    public async Task ReadAnUpdateCheckWithoutCheckedAtAsNever()
    {
        await WriteRawAsync("update-check.json", """{ "newest": "0.21.0" }""");

        (await Store.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Never());
    }
    [Fact]
    public async Task ReadAConfigNamingASettingTwiceAsMissing()
    {
        await WriteRawAsync("config.json", """{ "repositoryRoots": ["D:\\work"], "repositoryRoots": ["E:\\other"] }""");

        (await Store.ReadConfigAsync()).ShouldBe(UserConfig.Missing);
    }

    [Fact]
    public async Task SkipARecentRepositoryNamingItsPathTwice()
    {
        await WriteRawAsync(@"recent\full.json", """{ "path": "C:\\Users\\me\\source\\repos\\Northwind.Billing", "usedAt": "2026-10-23T12:00:00+00:00" }""");
        await WriteRawAsync(@"recent\twice.json", """{ "path": "C:\\Users\\me\\source\\repos\\Northwind.Orders", "path": "C:\\Users\\me\\source\\repos\\Northwind.Orders", "usedAt": "2027-01-01T00:00:00+00:00" }""");

        (await Store.ReadRecentRepositoriesAsync()).ShouldBe([FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing")]);
    }
    [Fact]
    public async Task ReadAConfigHoldingAnUnknownPropertyAsItsKnownSettings()
    {
        await WriteRawAsync("config.json", """{ "repositoryRoots": ["D:\\work"], "theme": "dark" }""");

        (await Store.ReadConfigAsync()).ShouldBe(new UserConfig([@"D:\work"]));
    }

    [Fact]
    public async Task ReadAConfigWhoseNamesAreInAnotherCase()
    {
        await WriteRawAsync("config.json", """{ "RepositoryRoots": ["D:\\work"] }""");

        (await Store.ReadConfigAsync()).ShouldBe(new UserConfig([@"D:\work"]));
    }

    [Fact]
    public async Task ReadANullWorktreeRootAsMissing()
    {
        await WriteRawAsync("config.json", """{ "repositoryRoots": ["D:\\work"], "worktreeRoot": null }""");

        (await Store.ReadConfigAsync()).ShouldBe(new UserConfig([@"D:\work"]));
    }

    [Fact]
    public async Task ReadACreatedWorktreeHoldingAnUnknownKey()
    {
        await WriteRawAsync(@"created\note.json", CreatedRecordJson.Replace("\"createdAt\"", "\"note\": \"by hand\",\"createdAt\"", StringComparison.Ordinal));

        (await Store.ReadCreatedWorktreesAsync()).Single().Branch.ShouldBe(BranchName.From("fix-123"));
    }
    /// <summary>The created-worktree record for Northwind.Billing-invoice-pdf, its branch member written as the JSON given, or left out when null.</summary>
    private static string CreatedRecordWith(string? branch)
    {
        string branchMember = branch is null ? string.Empty : $"\"branch\": {branch},\n  ";

        return $$"""
            {
              "path": "C:\\Users\\me\\source\\worktrees\\Northwind.Billing-invoice-pdf",
              {{branchMember}}"repository": "C:\\Users\\me\\source\\repos\\Northwind.Billing",
              "createdAt": "2026-10-23T12:00:00+00:00"
            }
            """;
    }
    private async Task WriteRawAsync(string relativeFile, string json)
    {
        string file = Path.Combine(folder, relativeFile);
        Directory.CreateDirectory(Path.GetDirectoryName(file) ?? folder);
        await File.WriteAllTextAsync(file, json, TestContext.Current.CancellationToken);
    }
    /// <summary>update-check.json exactly as the store wrote it before the record had named cases, with the newest member's JSON.</summary>
    private static string UpdateCheckJson(string newestJson) => $$"""
        {
          "checkedAt": "2026-10-23T12:00:00+00:00",
          "newest": {{newestJson}}
        }
        """;

    private static readonly KnownAccount Work = new(OrganisationId.From("6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91"), "me@northwind.example", "Northwind Traders", AccountLabel.From("work"));
    private static readonly KnownAccount Personal = new(OrganisationId.From("0b9d4e2f-7a6c-4f3e-8d1b-5c2a9e7f4b60"), "me@home.example", "Personal", AccountLabel.From("2"));

    [Fact]
    public async Task ReadNoAccountsBeforeAnyIsWritten()
    {
        (await Store.ReadAccountsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task ReadBackTheAccountsWritten()
    {
        await Store.WriteAccountsAsync([Work, Personal]);

        (await Store.ReadAccountsAsync()).ShouldBe([Work, Personal]);
        string written = await File.ReadAllTextAsync(Path.Combine(folder, "accounts.json"), TestContext.Current.CancellationToken);
        written.ReplaceLineEndings("\n").ShouldContain("\"organisationId\": \"6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91\",\n      \"email\": \"me@northwind.example\",\n      \"organisationName\": \"Northwind Traders\",\n      \"label\": \"work\"");
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("""{"accounts": null}""")]
    [InlineData("""{"accounts": [], "accounts": []}""")]
    [InlineData("""{"accounts": [{"organisationId": "6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91", "email": "me@northwind.example", "label": "work"}]}""")]
    public async Task ReadAnUnreadableAccountsFileAsNone(string json)
    {
        await WriteRawAsync("accounts.json", json);

        (await Store.ReadAccountsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task SkipAnAccountWhoseIdOrLabelIsNotOne()
    {
        await WriteRawAsync("accounts.json", """
            {"accounts": [
              {"organisationId": "northwind", "email": "me@northwind.example", "organisationName": "Northwind Traders", "label": "work"},
              {"organisationId": "0b9d4e2f-7a6c-4f3e-8d1b-5c2a9e7f4b60", "email": "me@home.example", "organisationName": "Personal", "label": "far too long"},
              {"organisationId": "6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91", "email": "me@northwind.example", "organisationName": "Northwind Traders", "label": "work"}
            ]}
            """);

        (await Store.ReadAccountsAsync()).ShouldBe([Work]);
    }

    [Theory]
    [InlineData("""{"organisationId": "0b9d4e2f-7a6c-4f3e-8d1b-5c2a9e7f4b60", "email": "me@home.example", "label": "2"}""")]
    [InlineData("""{"organisationId": "0b9d4e2f-7a6c-4f3e-8d1b-5c2a9e7f4b60", "email": null, "organisationName": "Personal", "label": "2"}""")]
    [InlineData("null")]
    [InlineData("7")]
    public async Task KeepTheOtherAccountsWhenOneEntryLacksAMember(string entry)
    {
        await WriteRawAsync("accounts.json", $$"""
            {"accounts": [
              {{entry}},
              {"organisationId": "6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91", "email": "me@northwind.example", "organisationName": "Northwind Traders", "label": "work"}
            ]}
            """);

        (await Store.ReadAccountsAsync()).ShouldBe([Work]);
    }

    [Fact]
    public async Task ForgetARecordWhoseFileIsReadOnlyWithoutThrowing()
    {
        CreatedWorktree first = new(FolderPath.From(@"C:\repos\A-fix"), BranchName.From("fix"), FolderPath.From(@"C:\repos\A"), Noon);
        await Store.RecordCreatedWorktreeAsync(first);
        foreach (string file in Directory.GetFiles(Path.Combine(folder, "created")))
        {
            File.SetAttributes(file, FileAttributes.ReadOnly);
        }

        await Store.ForgetCreatedWorktreeAsync(first.Path);

        (await Store.ReadCreatedWorktreesAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task LeaveAReadOnlyRecordItStillCannotDeleteWithoutThrowing()
    {
        CreatedWorktree first = new(FolderPath.From(@"C:\repos\A-fix"), BranchName.From("fix"), FolderPath.From(@"C:\repos\A"), Noon);
        await Store.RecordCreatedWorktreeAsync(first);
        string file = Directory.GetFiles(Path.Combine(folder, "created")).Single();
        File.SetAttributes(file, FileAttributes.ReadOnly);

        await using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            await Store.ForgetCreatedWorktreeAsync(first.Path);
        }

        (await Store.ReadCreatedWorktreesAsync()).ShouldBe([first]);
        File.SetAttributes(file, FileAttributes.Normal);
    }

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}