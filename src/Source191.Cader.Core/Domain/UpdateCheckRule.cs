namespace Source191.Cader.Domain;

/// <summary>When the console asks for its newest release, which answer counts, and whether it is worth offering, on the channel the copy follows.</summary>
public static class UpdateCheckRule
{
    /// <summary>With no previous check: only a running version the channel follows, with the check on, and straight away.</summary>
    public static bool ShouldCheck(ToolVersion running, UpdateChannel channel, bool enabled) => enabled && CurrentOf(running, channel) is not null;

    /// <summary>Only a running version the channel follows, with the check on, and only when it last checked a day or more ago, or in a future a clock moved back from.</summary>
    public static bool ShouldCheck(ToolVersion running, UpdateChannel channel, bool enabled, DateTimeOffset lastCheckedAt, DateTimeOffset now) =>
        ShouldCheck(running, channel, enabled) && (now - lastCheckedAt >= RefreshTimes.UpdateCheck || now < lastCheckedAt);

    /// <summary>The update key's: as above, but only when it last checked five minutes or more ago, or in a future a clock moved back from.</summary>
    public static bool ShouldAsk(ToolVersion running, UpdateChannel channel, bool enabled, DateTimeOffset lastCheckedAt, DateTimeOffset now) =>
        ShouldCheck(running, channel, enabled) && (now - lastCheckedAt >= RefreshTimes.UpdateAskAgain || now < lastCheckedAt);

    /// <summary>The highest version in the list the channel follows, or none; text that is not a version is skipped.</summary>
    public static NewestRelease Newest(IEnumerable<string> versions, UpdateChannel channel)
    {
        ReleaseVersion? highest = ReleaseVersion.Parsed(versions)
            .Where(version => Follows(channel, version))
            .Max();

        return highest is null ? new NewestRelease.None() : new NewestRelease.Found(highest);
    }

    /// <summary>
    /// A local build is never offered one; otherwise an update is offered only to a running version the channel follows, with the
    /// check on, and only when the newest known release is one the channel follows and is higher.
    /// </summary>
    public static UpdateStatus Offer(ToolVersion running, UpdateChannel channel, bool enabled, NewestRelease newest)
    {
        if (channel is UpdateChannel.Local)
        {
            return new UpdateStatus.LocalBuild();
        }

        ReleaseVersion? current = CurrentOf(running, channel);
        if (!enabled || current is null)
        {
            return new UpdateStatus.Off();
        }

        return newest is NewestRelease.Found found && Follows(channel, found.Version) && found.Version.IsHigherThan(current)
            ? new UpdateStatus.Available(current, found.Version)
            : new UpdateStatus.UpToDate(current);
    }

    /// <summary>The running version when the channel follows it: a stable one on the stable channel, any on the preview channel, none on a local build.</summary>
    private static ReleaseVersion? CurrentOf(ToolVersion running, UpdateChannel channel) =>
        ReleaseVersion.TryParse(running.Text, out ReleaseVersion? version) && Follows(channel, version) ? version : null;

    private static bool Follows(UpdateChannel channel, ReleaseVersion version) => channel switch
    {
        UpdateChannel.Stable => !version.IsPrerelease,
        UpdateChannel.Preview => true,
        UpdateChannel.Local => false,
    };
}