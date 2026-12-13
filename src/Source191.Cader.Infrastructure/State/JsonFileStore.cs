using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Source191.Cader.Adapters.State;

/// <summary>
/// The only state the console owns, under one folder: tab registrations, recent repositories and worktrees the console
/// created and session descriptions (one file each, so two console processes writing at once cannot lose each other's records), config, the
/// last update check, the last version run and the Claude Code version last read. A missing, corrupt or unreadable file reads as empty, and so does one that holds null for a value it must have, leaves one out or names a key twice. Every write goes
/// beside the file and is moved over it. The single-file recent.json of earlier versions is imported once and
/// removed; the created.json, the descriptions\ folder and sessions.json of earlier versions are no longer read.
/// </summary>
public sealed class JsonFileStore(string folder, TimeProvider clock) : ITabRegistry, IRecentRepositories, ICreatedWorktrees, IUserConfig, IUpdateCheckRecords, ILastRunVersion, IKnownAccounts, IClaudeVersionRecords, ISessionDescriptions
{
    private const int RecentLimit = 10;

    // Enums are written as their names, so config.json keeps reading "RemoteDefault" and "Head", and a number where a
    // name belongs is a corrupt file rather than an undefined value; paths, branch names and tab owners are written as
    // the plain strings earlier versions wrote. A member that is not nullable is required: null for it, or leaving it
    // out, is a JsonException (RespectNullableAnnotations, RespectRequiredConstructorParameters), and so is naming a key
    // twice (AllowDuplicateProperties), each read as a corrupt file; a nullable member has an explicit null default.
    // Unknown properties and other letter cases stay accepted, which JsonSerializerDefaults.Strict would refuse: a
    // config.json from a newer or older Cader would then read as missing and the next save would overwrite its settings.
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false), new TextValueJsonConverter<FolderPath>(), new TextValueJsonConverter<BranchName>(), new TabOwnerJsonConverter() },
    };

    /// <summary>config.json leaves out what it holds no value for, rather than naming it null.</summary>
    private static readonly JsonSerializerOptions ConfigOptions = new(Options) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private string TabsFolder => Path.Combine(folder, "tabs");

    private string RecentFolder => Path.Combine(folder, "recent");

    private string LegacyRecentFile => Path.Combine(folder, "recent.json");

    private string CreatedFolder => Path.Combine(folder, "created");

    /// <summary>The settings file, which the Config tab names.</summary>
    public string ConfigFile => Path.Combine(folder, "config.json");

    /// <summary>Not <c>descriptions</c>, which earlier versions wrote and which is neither read nor deleted.</summary>
    private string SessionDescriptionsFolder => Path.Combine(folder, "session-descriptions");

    private string DescriptionListingsFolder => Path.Combine(SessionDescriptionsFolder, "listed");

    private string UpdateCheckPath => Path.Combine(folder, "update-check.json");

    private string LastRunPath => Path.Combine(folder, "last-run.json");

    private string AccountsPath => Path.Combine(folder, "accounts.json");

    private string ClaudeVersionPath => Path.Combine(folder, "claude-version.json");

    public async Task<IReadOnlyList<TabRegistration>> ReadTabsAsync() => [.. (await ReadAllAsync<TabFile>(TabsFolder)).Select(file => file.ToRegistration())];

    public Task WriteTabAsync(TabRegistration registration) => WriteJsonAsync(Path.Combine(TabsFolder, $"{registration.Id:N}.json"), TabFile.From(registration));

    public Task RemoveTabAsync(Guid id)
    {
        TryDelete(Path.Combine(TabsFolder, $"{id:N}.json"));

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<FolderPath>> ReadRecentRepositoriesAsync()
    {
        await ImportLegacyRecentAsync();
        IReadOnlyList<RecentRepository> recent = await ReadAllAsync<RecentRepository>(RecentFolder);

        return [.. recent.OrderByDescending(entry => entry.UsedAt).DistinctBy(entry => entry.Path.Key).Take(RecentLimit).Select(entry => entry.Path)];
    }

    public async Task RecordRecentRepositoryAsync(FolderPath repository)
    {
        await ImportLegacyRecentAsync();
        await WriteJsonAsync(RecentFile(repository), new RecentRepository(repository, clock.GetUtcNow()));
        await TrimRecentAsync();
    }

    public async Task<IReadOnlyList<CreatedWorktree>> ReadCreatedWorktreesAsync() => await ReadAllAsync<CreatedWorktree>(CreatedFolder);

    public Task RecordCreatedWorktreeAsync(CreatedWorktree worktree) => WriteJsonAsync(CreatedFile(worktree.Path), worktree);

    public Task ForgetCreatedWorktreeAsync(FolderPath path)
    {
        TryDelete(CreatedFile(path));

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<DescribedSession>> ReadDescriptionsAsync() => [.. (await ReadAllAsync<DescriptionFile>(SessionDescriptionsFolder)).Select(file => file.ToDescribed()).OfType<DescribedSession>()];

    public Task WriteDescriptionAsync(DescribedSession described) => WriteJsonAsync(DescriptionPath(described.Job), DescriptionFile.From(described));

    public async Task<IReadOnlyList<DescriptionListing>> ReadListingsAsync() => [.. (await ReadAllAsync<ListingFile>(DescriptionListingsFolder)).Select(file => file.ToListing()).OfType<DescriptionListing>()];

    public Task RecordListingAsync(DescriptionListing listing) => WriteJsonAsync(ListingPath(listing.Job), ListingFile.From(listing));

    public Task ForgetDescriptionAsync(JobId job)
    {
        TryDelete(DescriptionPath(job));
        TryDelete(ListingPath(job));

        return Task.CompletedTask;
    }

    public async Task<UserConfig> ReadConfigAsync() => await ReadJsonAsync<UserConfig>(ConfigFile) ?? UserConfig.Missing;

    /// <summary>
    /// Read again first: a file that exists but does not read gave every default, so writing would put those defaults
    /// over settings the user still has there. The message is shown in the status line, so it is written for the user.
    /// </summary>
    public async Task WriteConfigAsync(UserConfig config)
    {
        if (await ConfigUnreadableAsync())
        {
            throw new IOException($"Cader will not save over {ConfigFile}: it could not be read. Fix or remove it, then save again.");
        }

        await WriteJsonAsync(ConfigFile, config, ConfigOptions);
    }

    public async Task<bool> ConfigUnreadableAsync() => File.Exists(ConfigFile) && await ReadJsonAsync<UserConfig>(ConfigFile) is null;

    public async Task<UpdateCheckRecord> ReadUpdateCheckAsync()
    {
        UpdateCheckFile? file = await ReadJsonAsync<UpdateCheckFile>(UpdateCheckPath);

        return file is null ? new UpdateCheckRecord.Never() : new UpdateCheckRecord.Checked(file.CheckedAt, NewestOf(file.Newest), NotesOf(file.Notes));
    }

    public Task WriteUpdateCheckAsync(UpdateCheckRecord.Checked record) => WriteJsonAsync(UpdateCheckPath, new UpdateCheckFile(record.CheckedAt, RecordedText(record.Newest), RecordedNotes(record.NewestNotes)));

    public async Task<LastRun> ReadLastRunAsync()
    {
        LastRunFile? file = await ReadJsonAsync<LastRunFile>(LastRunPath);

        return ReleaseVersion.TryParse(file?.Version, out ReleaseVersion? version) ? new LastRun.Ran(version) : new LastRun.Never();
    }

    public Task WriteLastRunAsync(ReleaseVersion version) => WriteJsonAsync(LastRunPath, new LastRunFile(version.ToString()));

    /// <summary>A file missing a value, or naming a version that is not one, is no record, so the version is read again.</summary>
    public async Task<ClaudeVersionRecord> ReadClaudeVersionAsync()
    {
        ClaudeVersionFile? file = await ReadJsonAsync<ClaudeVersionFile>(ClaudeVersionPath);

        return file is not null && ReleaseVersion.TryParse(file.Version, out _)
            ? new ClaudeVersionRecord.Remembered(new FileStamp(file.Length, file.LastWrite), file.Version)
            : new ClaudeVersionRecord.None();
    }

    public Task WriteClaudeVersionAsync(ClaudeVersionRecord.Remembered record) =>
        WriteJsonAsync(ClaudeVersionPath, new ClaudeVersionFile(record.Executable.Length, record.Executable.LastWrite, record.Version));

    /// <summary>
    /// Each entry is read on its own: one that is not an account (null, a value of the wrong kind, a member missing or
    /// null) or whose id or label is not one is left out; the rest are kept, so one bad hand edit loses only itself.
    /// </summary>
    public async Task<IReadOnlyList<KnownAccount>> ReadAccountsAsync()
    {
        AccountsListing? file = await ReadJsonAsync<AccountsListing>(AccountsPath);

        return file is null ? [] : [.. file.Accounts.Select(EntryOf).OfType<AccountEntry>().Select(entry => entry.ToAccount()).OfType<KnownAccount>()];
    }

    private static AccountEntry? EntryOf(JsonElement element)
    {
        try
        {
            return element.Deserialize<AccountEntry>(Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public Task WriteAccountsAsync(IReadOnlyList<KnownAccount> accounts) => WriteJsonAsync(AccountsPath, new AccountsFile([.. accounts.Select(AccountEntry.From)]));

    /// <summary>The notes as the file keeps them, the changelog text read from GitHub; text that is not a changelog, or none, is no notes.</summary>
    private static ReleaseNotes NotesOf(string? text) => ReleaseNotes.TryParse(text, out ReleaseNotes? notes) ? notes : ReleaseNotes.None;

    /// <summary>No notes are left out of the file, which then reads as every earlier version wrote it.</summary>
    private static string? RecordedNotes(ReleaseNotes notes) => notes.Text.Length == 0 ? null : notes.Text;
    /// <summary>The newest release the file names: a version as Found, any other text as Unreadable, and no text as None.</summary>
    private static NewestRelease NewestOf(string? text) => text is string recorded ? NewestRelease.Recorded(recorded) : new NewestRelease.None();

    /// <summary>The file keeps the newest release as text, and no text when there is none.</summary>
    private static string? RecordedText(NewestRelease newest)
    {
        return newest switch
        {
            NewestRelease.Found found => found.Version.ToString(),
            NewestRelease.None => null,
            NewestRelease.Unreadable unreadable => unreadable.Text,
        };
    }

    private string RecentFile(FolderPath repository) => Path.Combine(RecentFolder, $"{FileKey(repository.Key)}.json");

    /// <summary>The old single list, most recent first, becomes one file each with descending timestamps so the order survives.</summary>
    private async Task ImportLegacyRecentAsync()
    {
        List<string>? legacy = await ReadJsonAsync<List<string>>(LegacyRecentFile);
        if (legacy is null)
        {
            return;
        }

        DateTimeOffset now = clock.GetUtcNow();
        foreach ((FolderPath repository, int index) in legacy.Parsed<FolderPath>().Select((repository, index) => (repository, index)))
        {
            await WriteJsonAsync(RecentFile(repository), new RecentRepository(repository, now.AddSeconds(-index)));
        }

        TryDelete(LegacyRecentFile);
    }

    private string ListingPath(JobId job) => Path.Combine(DescriptionListingsFolder, $"{job.Value.ToLowerInvariant()}.json");

    private string DescriptionPath(JobId job) => Path.Combine(SessionDescriptionsFolder, $"{job.Value.ToLowerInvariant()}.json");

    private string CreatedFile(FolderPath path) => Path.Combine(CreatedFolder, $"{FileKey(path.Value.ToUpperInvariant())}.json");

    private async Task TrimRecentAsync()
    {
        IReadOnlyList<RecentRepository> recent = await ReadAllAsync<RecentRepository>(RecentFolder);
        foreach (RecentRepository stale in recent.OrderByDescending(entry => entry.UsedAt).DistinctBy(entry => entry.Path.Key).Skip(RecentLimit))
        {
            TryDelete(RecentFile(stale.Path));
        }
    }

    private static string FileKey(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16].ToLowerInvariant();

    private static async Task<IReadOnlyList<T>> ReadAllAsync<T>(string directory)
        where T : class
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        List<T> items = [];
        foreach (string file in Directory.EnumerateFiles(directory, "*.json"))
        {
            T? item = await ReadJsonAsync<T>(file);
            if (item is not null)
            {
                items.Add(item);
            }
        }

        return items;
    }

    /// <summary>
    /// Reads one record. Another console process may be replacing or deleting the file at the same moment, so the
    /// stream allows sharing and a file that is locked, gone or half-written reads as absent rather than failing the
    /// whole read; the next refresh sees the finished file.
    /// </summary>
    private static async Task<T?> ReadJsonAsync<T>(string file)
        where T : class
    {
        if (!File.Exists(file))
        {
            return null;
        }

        try
        {
            await using FileStream stream = new(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

            return await JsonSerializer.DeserializeAsync<T>(stream, Options);
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Writes one record beside its file and moves it over, so a crash, a kill or a full disc leaves the previous file
    /// and no reader sees a half-written one. Readers open with delete sharing, which is what lets the move replace a
    /// file another console process has open. The temporary name is unique because a tab file has two writers.
    /// </summary>
    private static Task WriteJsonAsync<T>(string file, T value) => WriteJsonAsync(file, value, Options);

    private static async Task WriteJsonAsync<T>(string file, T value, JsonSerializerOptions options)
    {
        if (Path.GetDirectoryName(file) is string folder)
        {
            Directory.CreateDirectory(folder);
        }

        string temporary = $"{file}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (FileStream stream = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(stream, value, options);
            }

            ReplaceOrMove(temporary, file);
        }
        catch
        {
            TryDelete(temporary);

            throw;
        }
    }

    /// <summary>
    /// File.Move with overwrite is refused over a file another process holds open even with delete sharing, where
    /// File.Replace is not, so an existing file is replaced and only a missing one is moved into place.
    /// </summary>
    private static void ReplaceOrMove(string temporary, string file)
    {
        try
        {
            File.Replace(temporary, file, destinationBackupFileName: null);
        }
        catch (FileNotFoundException)
        {
            File.Move(temporary, file);
        }
    }

    /// <summary>
    /// A file another process is reading or has already removed is not an error; it will be gone soon enough. A record
    /// made read-only is Cader's own, so the attribute is cleared and it is deleted; one that still cannot be is left.
    /// </summary>
    private static void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (IOException)
        {
            // Left for the next read or write to clear.
        }
        catch (UnauthorizedAccessException)
        {
            DeleteReadOnly(file);
        }
    }

    private static void DeleteReadOnly(string file)
    {
        try
        {
            File.SetAttributes(file, File.GetAttributes(file) & ~FileAttributes.ReadOnly);
            File.Delete(file);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Denied to this user, not merely read-only: left as it is.
        }
    }

    private sealed record RecentRepository(FolderPath Path, DateTimeOffset UsedAt);

    /// <summary>update-check.json as written, <c>{"checkedAt": ..., "newest": "0.10.0"}</c> or <c>"newest": null</c>, and <c>"notes"</c> (the newest release's notes as read) only when there are some, so without them it is the same file every earlier version wrote.</summary>
    private sealed record UpdateCheckFile(DateTimeOffset CheckedAt, string? Newest = null, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Notes = null);

    /// <summary>last-run.json, <c>{"version": "0.21.0"}</c>: the released version that last ran.</summary>
    private sealed record LastRunFile(string? Version = null);

    /// <summary>claude-version.json, <c>{"length": 241172480, "lastWrite": ..., "version": "2.1.330"}</c>: the Claude Code version last read and its executable's stamp, never its path.</summary>
    private sealed record ClaudeVersionFile(long Length, DateTimeOffset LastWrite, string Version);

    /// <summary>session-descriptions\&lt;job id&gt;.json, <c>{"job": "81cdb0f9", "text": ..., "lastListed": ...}</c>: what a person said the session is for.</summary>
    private sealed record DescriptionFile(string Job, string Text, DateTimeOffset LastListed)
    {
        public static DescriptionFile From(DescribedSession described) => new(described.Job.Value, described.Description.Value, described.LastListed);

        public DescribedSession? ToDescribed() =>
            JobId.TryParse(Job, out JobId? job) && SessionDescription.TryParse(Text, out SessionDescription? description)
                ? new DescribedSession(job, description, LastListed)
                : null;
    }

    /// <summary>session-descriptions\listed\&lt;job id&gt;.json, <c>{"job": "81cdb0f9", "lastListed": ..., "missed": false}</c>: when a described session was last listed.</summary>
    private sealed record ListingFile(string Job, DateTimeOffset LastListed, bool Missed)
    {
        public static ListingFile From(DescriptionListing listing) => new(listing.Job.Value, listing.LastListed, listing.Missed);

        public DescriptionListing? ToListing() => JobId.TryParse(Job, out JobId? job) ? new DescriptionListing(job, LastListed, Missed) : null;
    }

    /// <summary>accounts.json, <c>{"accounts": [{"organisationId": ..., "email": ..., "organisationName": ..., "label": "work", "renamed": true}]}</c>: the Claude accounts Cader has seen logged in.</summary>
    private sealed record AccountsFile(IReadOnlyList<AccountEntry> Accounts);

    /// <summary>accounts.json as read: the entries are kept raw, so <see cref="EntryOf"/> can read each on its own.</summary>
    private sealed record AccountsListing(IReadOnlyList<JsonElement> Accounts);

    /// <summary>One account as accounts.json keeps it; an entry written before <c>renamed</c> was recorded counts as renamed unless its label is a number, as Cader numbers a new account.</summary>
    private sealed record AccountEntry(string OrganisationId, string Email, string OrganisationName, string Label, bool? Renamed = null)
    {
        public static AccountEntry From(KnownAccount account) => new(account.Organisation.Value, account.Email, account.OrganisationName, account.Label.Value, account.Renamed);

        public KnownAccount? ToAccount() =>
            Domain.OrganisationId.TryParse(OrganisationId, out OrganisationId? organisation) && AccountLabel.TryParse(Label, out AccountLabel? label)
                ? new KnownAccount(organisation, Email, OrganisationName, label, Renamed ?? !label.Value.All(char.IsAsciiDigit))
                : null;
    }
}