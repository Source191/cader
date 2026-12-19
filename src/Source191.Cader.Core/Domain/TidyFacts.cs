namespace Source191.Cader.Domain;

/// <summary>
/// What removing one tidy-up line would lose: its changed files, its commits on no remote branch and outside its merged
/// pull request's head, a leftover folder's files, a lock, the session running in it, the stopped sessions that would
/// go with it, its ignored files outside build output, and when it last changed (its last commit and its merge).
/// </summary>
public sealed record TidyFacts(
    int ChangedFiles,
    int CommitsAtRisk,
    int LeftoverFiles,
    bool Locked,
    WorktreeSession Running,
    SessionNames StoppedSessions,
    IgnoredFileCount IgnoredFiles,
    RecordedTime LastCommit,
    RecordedTime Merged);