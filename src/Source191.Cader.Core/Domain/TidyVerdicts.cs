namespace Source191.Cader.Domain;

/// <summary>
/// Judges what removing one tidy-up line would lose. Blocks come first, in the order the remove key refuses (a running
/// session, a lock, then work at risk), so a line gives the reason the key would; then every minor loss together.
/// </summary>
public static class TidyVerdicts
{
    public static TidyVerdict Of(TidyFacts facts, DateTimeOffset now) => facts switch
    {
        { Running: WorktreeSession.Running running } => new TidyVerdict.Blocked(new TidyBlock.RunningSession(running.Name)),
        { Locked: true } => new TidyVerdict.Blocked(new TidyBlock.Locked()),
        { LeftoverFiles: > 0 } => new TidyVerdict.Blocked(new TidyBlock.LeftoverFiles(facts.LeftoverFiles, facts.LeftoverFiles >= WorktreeRemovalFacts.LeftoverFileLimit)),
        { ChangedFiles: > 0 } => new TidyVerdict.Blocked(new TidyBlock.Changes(facts.ChangedFiles)),
        { CommitsAtRisk: > 0 } => new TidyVerdict.Blocked(new TidyBlock.CommitsAtRisk(facts.CommitsAtRisk)),
        { IgnoredFiles: IgnoredFileCount.NotRead } => new TidyVerdict.Blocked(new TidyBlock.IgnoredFilesNotRead()),
        _ => MinorOrReady(MinorLosses(facts, now)),
    };

    /// <summary>Whether D on the line's row would remove it anyway: work at risk, but never a lock or a running session.</summary>
    public static bool NeedsForce(TidyBlock block) => block switch
    {
        TidyBlock.Changes or TidyBlock.CommitsAtRisk or TidyBlock.LeftoverFiles or TidyBlock.IgnoredFilesNotRead => true,
        TidyBlock.Locked or TidyBlock.RunningSession => false,
    };

    private static TidyVerdict MinorOrReady(IReadOnlyList<MinorLoss> losses) => losses.Count > 0 ? new TidyVerdict.Minor(losses) : new TidyVerdict.Ready();

    private static IReadOnlyList<MinorLoss> MinorLosses(TidyFacts facts, DateTimeOffset now) =>
    [
        .. facts.StoppedSessions.Count > 0 ? [new MinorLoss.StoppedSessions(facts.StoppedSessions)] : Array.Empty<MinorLoss>(),
        .. facts.IgnoredFiles is IgnoredFileCount.Counted { Count: > 0 } counted ? [new MinorLoss.IgnoredFiles(counted.Count)] : Array.Empty<MinorLoss>(),
        .. FinishedRecently(facts, now) ? [new MinorLoss.FinishedRecently()] : Array.Empty<MinorLoss>(),
    ];

    /// <summary>The later of the last commit and the merge, within <see cref="TidyRules.FinishedFor"/>; neither known is not recent.</summary>
    private static bool FinishedRecently(TidyFacts facts, DateTimeOffset now) =>
        new[] { facts.LastCommit, facts.Merged }.OfType<RecordedTime.At>().Select(time => time.When).DefaultIfEmpty(DateTimeOffset.MinValue).Max() is DateTimeOffset last
        && now - last < TidyRules.FinishedFor;
}