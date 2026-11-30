using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// The newest release the console knows of and its notes: read from the record at start, then asked of the source the install kind
/// follows (<see cref="UpdateSources"/>) at most once a day, on the copy's <see cref="UpdateChannel"/>, the notes only when that
/// release is newer than the running one and none are recorded for it. Once a prerelease is offered it also reads the
/// running copy's own notes from beside the program, which the update key compares a preview's entries with.
/// <see cref="UpdateWatch"/> runs <see cref="RunAsync"/> as the console opens and while it stays open, and the update key
/// <see cref="AskAsync"/>; the settings row, that key and the screen read <see cref="Status"/>, <see cref="Notes"/>, <see cref="OwnNotes"/> and
/// <see cref="TakeAnnouncement"/>, which never wait for it. A failed request records nothing, so the next hour, start or key tries again.
/// </summary>
public sealed class UpdateCheck(ToolVersion running, UpdateChannel channel, Func<bool> enabled, IUpdateCheckRecords records, IPackageVersions packages, IPackagedReleaseNotes packaged, TimeProvider clock)
{
    /// <summary>The winget package the check looks up and the winget update tab upgrades.</summary>
    public const string PackageId = "Source191.Cader";

    /// <summary>The winget source the check follows, and the only one the update tab upgrades from, whatever else the machine has configured.</summary>
    public const string Source = "winget";

    private readonly SharedSnapshot<KnownRelease> known = new(new KnownRelease(new NewestRelease.None(), ReleaseNotes.None, ReleaseNotes.None));
    private readonly SharedSnapshot<StatusMessage> announcement = new(StatusMessage.None);
    private readonly Lock gate = new();
    private Task<UpdateAnswer> latest = Task.FromResult<UpdateAnswer>(new UpdateAnswer.Unreachable());

    /// <summary>What the update key and the settings row offer now, read on every use so turning the setting off applies at once.</summary>
    public UpdateStatus Status => UpdateCheckRule.Offer(running, channel, enabled(), known.Value.Newest);

    /// <summary>The newest release's notes, or <see cref="ReleaseNotes.None"/> when none were read.</summary>
    public ReleaseNotes Notes => known.Value.Notes;

    /// <summary>The running copy's own notes, read once a prerelease is offered; <see cref="ReleaseNotes.None"/> before then or when they cannot be read.</summary>
    public ReleaseNotes OwnNotes => known.Value.OwnNotes;

    /// <summary>
    /// Once, after a check found a release newer than both the running version and the one recorded before:
    /// <see cref="StatusMessage.NewerReleaseFound"/>. Taking it clears it, so every later call answers
    /// <see cref="StatusMessage.None"/>; only the UI thread takes it.
    /// </summary>
    public StatusMessage TakeAnnouncement()
    {
        StatusMessage taken = announcement.Value;
        announcement.Replace(StatusMessage.None);

        return taken;
    }

    /// <summary>Cader's own check, at most once a day, which announces a newly found release.</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        NewestRelease before = new NewestRelease.None();
        await InTurnAsync(
            async () =>
            {
                UpdateCheckRecord record = await records.ReadUpdateCheckAsync();
                before = NewestIn(record);

                return await LookAsync(
                    record,
                    record switch
                    {
                        UpdateCheckRecord.Checked last => UpdateCheckRule.ShouldCheck(running, channel, enabled(), last.CheckedAt, clock.GetUtcNow()),
                        UpdateCheckRecord.Never => UpdateCheckRule.ShouldCheck(running, channel, enabled()),
                    },
                    cancellationToken);
            });
        if (Status is UpdateStatus.Available available && IsNewerThan(available.Newest, before))
        {
            Announce(available.Newest);
        }
    }

    /// <summary>The update key's: asks now unless the source was asked in the last five minutes, by this console or another, and announces nothing, as the key shows what it found.</summary>
    public Task<UpdateAnswer> AskAsync(CancellationToken cancellationToken) => InTurnAsync(
        async () =>
        {
            UpdateCheckRecord record = await records.ReadUpdateCheckAsync();

            return await LookAsync(
                record,
                record switch
                {
                    UpdateCheckRecord.Checked last => UpdateCheckRule.ShouldAsk(running, channel, enabled(), last.CheckedAt, clock.GetUtcNow()),
                    UpdateCheckRecord.Never => UpdateCheckRule.ShouldCheck(running, channel, enabled()),
                },
                cancellationToken);
        });

    /// <summary>Has the console say, at its next redraw, that this release is available.</summary>
    public void Announce(ReleaseVersion newest) => announcement.Replace(new StatusMessage.NewerReleaseFound(newest));

    /// <summary>One look at a time, so a look that waited finds what the one before it recorded and asks nothing.</summary>
    private Task<UpdateAnswer> InTurnAsync(Func<Task<UpdateAnswer>> look)
    {
        lock (gate)
        {
            latest = AfterAsync(latest, look);

            return latest;
        }
    }

    private static async Task<UpdateAnswer> AfterAsync(Task before, Func<Task<UpdateAnswer>> look)
    {
        await before.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        return await look();
    }

    private async Task<UpdateAnswer> LookAsync(UpdateCheckRecord record, bool due, CancellationToken cancellationToken)
    {
        DateTimeOffset now = clock.GetUtcNow();
        KnownRelease recorded = new(NewestIn(record), NotesIn(record), await OwnNotesForAsync(NewestIn(record), known.Value.OwnNotes));
        known.Replace(recorded);
        if (!due)
        {
            return record is UpdateCheckRecord.Checked last ? new UpdateAnswer.Known(now - last.CheckedAt) : new UpdateAnswer.Unreachable();
        }

        if (await packages.ListAsync(PackageId, cancellationToken) is not VersionListing.Listed listed)
        {
            return new UpdateAnswer.Unreachable();
        }

        NewestRelease found = UpdateCheckRule.Newest(listed.Versions, channel);
        ReleaseNotes notes = await NotesOfAsync(found, recorded, cancellationToken);
        await records.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(now, found, notes));
        known.Replace(new KnownRelease(found, notes, await OwnNotesForAsync(found, recorded.OwnNotes)));

        return new UpdateAnswer.Known(TimeSpan.Zero);
    }

    private static NewestRelease NewestIn(UpdateCheckRecord record) => record switch
    {
        UpdateCheckRecord.Checked last => last.Newest,
        UpdateCheckRecord.Never => new NewestRelease.None(),
    };

    private static ReleaseNotes NotesIn(UpdateCheckRecord record) => record switch
    {
        UpdateCheckRecord.Checked last => last.NewestNotes,
        UpdateCheckRecord.Never => ReleaseNotes.None,
    };

    /// <summary>The notes of a release worth offering: those already recorded for it, or else asked for once; none for a release that is not newer.</summary>
    private async Task<ReleaseNotes> NotesOfAsync(NewestRelease found, KnownRelease recorded, CancellationToken cancellationToken)
    {
        if (UpdateCheckRule.Offer(running, channel, enabled(), found) is not UpdateStatus.Available available)
        {
            return ReleaseNotes.None;
        }

        if (recorded.Newest == found && recorded.Notes != ReleaseNotes.None)
        {
            return recorded.Notes;
        }

        PackageNotes read = await packages.NotesAsync(PackageId, available.Newest, cancellationToken);

        return read is PackageNotes.Read text && ReleaseNotes.TryParse(text.Text, out ReleaseNotes? notes) ? notes : ReleaseNotes.None;
    }

    /// <summary>The running copy's notes when <paramref name="newest"/> is a prerelease on offer and none were read yet; otherwise those already read.</summary>
    private async Task<ReleaseNotes> OwnNotesForAsync(NewestRelease newest, ReleaseNotes read)
    {
        if (read != ReleaseNotes.None || UpdateCheckRule.Offer(running, channel, enabled(), newest) is not UpdateStatus.Available { Newest.IsPrerelease: true })
        {
            return read;
        }

        return await packaged.ReadAsync() is PackageNotes.Read text && ReleaseNotes.TryParse(text.Text, out ReleaseNotes? notes) ? notes : ReleaseNotes.None;
    }

    private static bool IsNewerThan(ReleaseVersion version, NewestRelease recorded) => recorded is not NewestRelease.Found before || version.IsHigherThan(before.Version);

    /// <summary>The newest release, its notes and the running copy's own, replaced together so a reader never sees one without the others.</summary>
    private sealed record KnownRelease(NewestRelease Newest, ReleaseNotes Notes, ReleaseNotes OwnNotes);
}