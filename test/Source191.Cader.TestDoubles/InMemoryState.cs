using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.TestDoubles;

/// <summary>
/// Every state port in memory, with the same rules as the file store: recent repositories most recent first and
/// capped at ten, one created-worktree record per path.
/// </summary>
public sealed class InMemoryState : ITabRegistry, IRecentRepositories, ICreatedWorktrees, IUserConfig, IUpdateCheckRecords, ILastRunVersion, IKnownAccounts, IClaudeVersionRecords, ISessionDescriptions
{
    private const int RecentLimit = 10;

    private readonly Lock gate = new();
    private readonly Dictionary<Guid, TabRegistration> tabs = [];
    private readonly List<FolderPath> recent = [];
    private readonly List<CreatedWorktree> created = [];
    private UpdateCheckRecord updateCheck = new UpdateCheckRecord.Never();
    private UserConfig config = UserConfig.Missing;
    private LastRun lastRun = new LastRun.Never();
    private ClaudeVersionRecord claudeVersion = new ClaudeVersionRecord.None();
    private IReadOnlyList<KnownAccount> accounts = [];
    private readonly Dictionary<JobId, DescribedSession> descriptions = [];
    private readonly Dictionary<JobId, DescriptionListing> listings = [];
    private Exception? nextRecordFailure;
    private Exception? nextDescriptionFailure;
    private Exception? nextDescriptionReadFailure;
    private Exception? nextClaudeVersionFailure;
    private Exception? updateCheckReadFailure;
    private Exception? nextLastRunFailure;
    private Exception? nextUpdateCheckFailure;
    private Task nextAccountWrite = Task.CompletedTask;
    private Task nextConfigWrite = Task.CompletedTask;
    private Task nextCreatedRead = Task.CompletedTask;

    public Task<IReadOnlyList<TabRegistration>> ReadTabsAsync()
    {
        lock (gate)
        {
            return Task.FromResult<IReadOnlyList<TabRegistration>>([.. tabs.Values]);
        }
    }

    public Task WriteTabAsync(TabRegistration registration)
    {
        lock (gate)
        {
            tabs[registration.Id] = registration;
        }

        return Task.CompletedTask;
    }

    public Task RemoveTabAsync(Guid id)
    {
        lock (gate)
        {
            tabs.Remove(id);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<FolderPath>> ReadRecentRepositoriesAsync()
    {
        lock (gate)
        {
            return Task.FromResult<IReadOnlyList<FolderPath>>([.. recent]);
        }
    }

    public Task RecordRecentRepositoryAsync(FolderPath repository)
    {
        lock (gate)
        {
            recent.RemoveAll(path => path.Equals(repository));
            recent.Insert(0, repository);
            if (recent.Count > RecentLimit)
            {
                recent.RemoveRange(RecentLimit, recent.Count - RecentLimit);
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>Makes the next <c>ReadCreatedWorktreesAsync</c> wait for the task before reading, as a slow state file would.</summary>
    public void HoldNextCreatedWorktreesRead(Task until)
    {
        lock (gate)
        {
            nextCreatedRead = until;
        }
    }

    public async Task<IReadOnlyList<CreatedWorktree>> ReadCreatedWorktreesAsync()
    {
        Task held;
        lock (gate)
        {
            held = nextCreatedRead;
            nextCreatedRead = Task.CompletedTask;
        }

        await held;
        lock (gate)
        {
            return [.. created];
        }
    }

    /// <summary>Makes the next <c>RecordCreatedWorktreeAsync</c> throw the exception, as a state file the file system refuses would.</summary>
    public void FailNextCreatedWorktreeRecord(Exception exception)
    {
        nextRecordFailure = exception;
    }

    public Task RecordCreatedWorktreeAsync(CreatedWorktree worktree)
    {
        if (nextRecordFailure is Exception failure)
        {
            nextRecordFailure = null;
            return Task.FromException(failure);
        }

        lock (gate)
        {
            created.RemoveAll(existing => existing.Path == worktree.Path);
            created.Add(worktree);
        }

        return Task.CompletedTask;
    }

    public Task ForgetCreatedWorktreeAsync(FolderPath path)
    {
        lock (gate)
        {
            created.RemoveAll(existing => existing.Path == path);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<DescribedSession>> ReadDescriptionsAsync()
    {
        lock (gate)
        {
            return nextDescriptionReadFailure is Exception failure ? Task.FromException<IReadOnlyList<DescribedSession>>(failure) : Task.FromResult<IReadOnlyList<DescribedSession>>([.. descriptions.Values]);
        }
    }

    /// <summary>Makes every <c>ReadDescriptionsAsync</c> throw, as a folder Windows denies would.</summary>
    public void FailDescriptionReads(Exception exception)
    {
        nextDescriptionReadFailure = exception;
    }

    /// <summary>Makes the next <c>WriteDescriptionAsync</c> throw, as a state file the file system refuses would.</summary>
    public void FailNextDescriptionWrite(Exception exception)
    {
        nextDescriptionFailure = exception;
    }

    public Task WriteDescriptionAsync(DescribedSession described)
    {
        if (nextDescriptionFailure is Exception failure)
        {
            nextDescriptionFailure = null;
            return Task.FromException(failure);
        }

        lock (gate)
        {
            descriptions[described.Job] = described;
        }

        return Task.CompletedTask;
    }

    /// <summary>How many listings have been recorded, for a fact that a start writes no more than it must.</summary>
    public int ListingsRecorded { get; private set; }

    public Task<IReadOnlyList<DescriptionListing>> ReadListingsAsync()
    {
        lock (gate)
        {
            return Task.FromResult<IReadOnlyList<DescriptionListing>>([.. listings.Values]);
        }
    }

    public Task RecordListingAsync(DescriptionListing listing)
    {
        lock (gate)
        {
            listings[listing.Job] = listing;
            ListingsRecorded++;
        }

        return Task.CompletedTask;
    }

    public Task ForgetDescriptionAsync(JobId job)
    {
        lock (gate)
        {
            descriptions.Remove(job);
            listings.Remove(job);
        }

        return Task.CompletedTask;
    }

    public Task<UserConfig> ReadConfigAsync()
    {
        lock (gate)
        {
            return Task.FromResult(ConfigUnreadable ? UserConfig.Missing : config);
        }
    }

    /// <summary>Makes the next <c>WriteConfigAsync</c> wait for the task before writing, as a slow state file would.</summary>
    public void HoldNextConfigWrite(Task until)
    {
        lock (gate)
        {
            nextConfigWrite = until;
        }
    }

    /// <summary>Makes config.json read as one that is there but cannot be read: missing, unreadable, and refusing a save as the file store does.</summary>
    public bool ConfigUnreadable { get; set; }

    public Task<bool> ConfigUnreadableAsync()
    {
        return Task.FromResult(ConfigUnreadable);
    }

    public async Task WriteConfigAsync(UserConfig config)
    {
        Task held;
        lock (gate)
        {
            held = nextConfigWrite;
            nextConfigWrite = Task.CompletedTask;
        }

        await held;
        if (ConfigUnreadable)
        {
            throw new IOException("Cader will not save over config.json: it could not be read. Fix or remove it, then save again.");
        }

        lock (gate)
        {
            this.config = config;
        }
    }

    public Task<UpdateCheckRecord> ReadUpdateCheckAsync()
    {
        lock (gate)
        {
            return updateCheckReadFailure is null ? Task.FromResult(updateCheck) : Task.FromException<UpdateCheckRecord>(updateCheckReadFailure);
        }
    }

    /// <summary>Every update check record read throws this, as a malformed or refused file does.</summary>
    public void FailUpdateCheckReads(Exception exception)
    {
        lock (gate)
        {
            updateCheckReadFailure = exception;
        }
    }

    /// <summary>The next last-run write throws this, as a refused or held file does; nothing is recorded.</summary>
    public void FailNextLastRunWrite(Exception exception)
    {
        lock (gate)
        {
            nextLastRunFailure = exception;
        }
    }

    /// <summary>The next update check record write throws this, as a refused or held file does; nothing is recorded.</summary>
    public void FailNextUpdateCheckWrite(Exception exception)
    {
        lock (gate)
        {
            nextUpdateCheckFailure = exception;
        }
    }

    public Task WriteUpdateCheckAsync(UpdateCheckRecord.Checked record)
    {
        lock (gate)
        {
            if (nextUpdateCheckFailure is Exception failure)
            {
                nextUpdateCheckFailure = null;
                return Task.FromException(failure);
            }
        }

        updateCheck = record;
        return Task.CompletedTask;
    }

    /// <summary>How many times the running version was recorded.</summary>
    public int LastRunWrites { get; private set; }

    public Task<LastRun> ReadLastRunAsync()
    {
        return Task.FromResult(lastRun);
    }

    public Task WriteLastRunAsync(ReleaseVersion version)
    {
        if (nextLastRunFailure is Exception failure)
        {
            nextLastRunFailure = null;
            return Task.FromException(failure);
        }

        lastRun = new LastRun.Ran(version);
        LastRunWrites++;
        return Task.CompletedTask;
    }

    public Task<ClaudeVersionRecord> ReadClaudeVersionAsync()
    {
        lock (gate)
        {
            return Task.FromResult(claudeVersion);
        }
    }

    /// <summary>Makes the next Claude version write throw, as a full disc or a locked file would.</summary>
    public void FailNextClaudeVersionWrite(Exception exception)
    {
        lock (gate)
        {
            nextClaudeVersionFailure = exception;
        }
    }

    public Task WriteClaudeVersionAsync(ClaudeVersionRecord.Remembered record)
    {
        lock (gate)
        {
            if (nextClaudeVersionFailure is Exception failure)
            {
                nextClaudeVersionFailure = null;
                return Task.FromException(failure);
            }

            claudeVersion = record;
        }

        return Task.CompletedTask;
    }

    /// <summary>How many times the remembered accounts were written.</summary>
    public int AccountWrites { get; private set; }

    public Task<IReadOnlyList<KnownAccount>> ReadAccountsAsync()
    {
        lock (gate)
        {
            return Task.FromResult(accounts);
        }
    }

    /// <summary>Makes the next <c>WriteAccountsAsync</c> wait for the task before writing, and fail if it faults, as a slow or refusing state file would.</summary>
    public void HoldNextAccountWrite(Task until)
    {
        lock (gate)
        {
            nextAccountWrite = until;
        }
    }

    public async Task WriteAccountsAsync(IReadOnlyList<KnownAccount> accounts)
    {
        Task held;
        lock (gate)
        {
            held = nextAccountWrite;
            nextAccountWrite = Task.CompletedTask;
        }

        await held;
        lock (gate)
        {
            this.accounts = [.. accounts];
            AccountWrites++;
        }
    }
}