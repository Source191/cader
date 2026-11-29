using Source191.Cader.Application;
using Source191.Cader.Ports;

namespace Source191.Cader.Core.Tests.Application;

public sealed class ChangeFilterShould
{
    [Theory]
    [InlineData(WatchKind.ClaudeSessions, "4242.json", FolderChangeKind.Created)]
    [InlineData(WatchKind.ClaudeSessions, "4242.json", FolderChangeKind.Changed)]
    [InlineData(WatchKind.ClaudeSessions, "4242.json", FolderChangeKind.Deleted)]
    [InlineData(WatchKind.ClaudeSessions, "4242.json", FolderChangeKind.Renamed)]
    [InlineData(WatchKind.ClaudeJobs, @"aba4b38e\state.json", FolderChangeKind.Created)]
    [InlineData(WatchKind.ClaudeJobs, @"aba4b38e\state.json", FolderChangeKind.Changed)]
    [InlineData(WatchKind.ClaudeJobs, @"aba4b38e\state.json", FolderChangeKind.Deleted)]
    [InlineData(WatchKind.ClaudeJobs, @"aba4b38e\state.json", FolderChangeKind.Renamed)]
    [InlineData(WatchKind.Root, "Northwind.Billing", FolderChangeKind.Created)]
    [InlineData(WatchKind.Root, "Northwind.Billing", FolderChangeKind.Deleted)]
    [InlineData(WatchKind.Root, "Northwind.Billing", FolderChangeKind.Renamed)]
    public void CountARecordOfWhatTheTabShows(WatchKind watch, string path, FolderChangeKind kind)
    {
        ChangeFilter.EffectOf(watch, new FolderChange(path, kind)).ShouldBe(ChangeEffect.Rescan);
    }

    [Theory]
    [InlineData("worktrees", FolderChangeKind.Created)]
    [InlineData("worktrees", FolderChangeKind.Deleted)]
    [InlineData("worktrees", FolderChangeKind.Renamed)]
    [InlineData(@"worktrees\feature", FolderChangeKind.Created)]
    [InlineData(@"worktrees\feature", FolderChangeKind.Deleted)]
    [InlineData(@"worktrees\feature", FolderChangeKind.Renamed)]
    [InlineData("HEAD", FolderChangeKind.Changed)]
    [InlineData("HEAD", FolderChangeKind.Renamed)]
    [InlineData(@"worktrees\feature\HEAD", FolderChangeKind.Changed)]
    [InlineData(@"worktrees\feature\HEAD", FolderChangeKind.Renamed)]
    public void KeepWorktreeRecordsAndHeadAsARescan(string path, FolderChangeKind kind)
    {
        ChangeFilter.EffectOf(WatchKind.Repository, new FolderChange(path, kind)).ShouldBe(ChangeEffect.Rescan);
    }

    /// <summary>What git writes for a commit, a fetch, a branch made or deleted, references packed, an upstream set and a worktree locked, as seen with git 2.56.1 on 29 November 2026.</summary>
    [Theory]
    [InlineData(@"refs\heads\fix-123", FolderChangeKind.Created)]
    [InlineData(@"refs\heads\fix-123", FolderChangeKind.Changed)]
    [InlineData(@"refs\heads\fix-123", FolderChangeKind.Deleted)]
    [InlineData(@"refs\heads\fix-123", FolderChangeKind.Renamed)]
    [InlineData(@"refs\heads\feature\refund-retry", FolderChangeKind.Renamed)]
    [InlineData(@"refs\remotes\origin\main", FolderChangeKind.Renamed)]
    [InlineData(@"refs\remotes\origin", FolderChangeKind.Changed)]
    [InlineData("packed-refs", FolderChangeKind.Renamed)]
    [InlineData("packed-refs", FolderChangeKind.Deleted)]
    [InlineData("FETCH_HEAD", FolderChangeKind.Created)]
    [InlineData("FETCH_HEAD", FolderChangeKind.Changed)]
    [InlineData("config", FolderChangeKind.Renamed)]
    [InlineData(@"worktrees\feature\locked", FolderChangeKind.Created)]
    [InlineData(@"worktrees\feature\locked", FolderChangeKind.Deleted)]
    [InlineData(@"worktrees\feature\gitdir", FolderChangeKind.Changed)]
    public void MarkAReferenceChangeStaleOnly(string path, FolderChangeKind kind)
    {
        ChangeFilter.EffectOf(WatchKind.Repository, new FolderChange(path, kind)).ShouldBe(ChangeEffect.StaleOnly);
    }

    [Theory]
    [InlineData(WatchKind.ClaudeSessions, "4242.1f9c03.key", FolderChangeKind.Created)]
    [InlineData(WatchKind.ClaudeSessions, @"archive\4242.json", FolderChangeKind.Created)]
    [InlineData(WatchKind.ClaudeSessions, @"refs\heads\fix-123", FolderChangeKind.Renamed)]
    [InlineData(WatchKind.ClaudeJobs, @"aba4b38e\state.json.tmp.4f0d6ab5", FolderChangeKind.Created)]
    [InlineData(WatchKind.ClaudeJobs, @"aba4b38e\state.json.tmp.4f0d6ab5", FolderChangeKind.Changed)]
    [InlineData(WatchKind.ClaudeJobs, @"aba4b38e\timeline.jsonl", FolderChangeKind.Changed)]
    [InlineData(WatchKind.ClaudeJobs, "aba4b38e", FolderChangeKind.Created)]
    [InlineData(WatchKind.ClaudeJobs, "state.json", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, "worktrees", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, @"worktrees\feature", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, @"worktrees\feature\index.lock", FolderChangeKind.Created)]
    [InlineData(WatchKind.Repository, @"worktrees\feature\index", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, @"worktrees\feature\HEAD.lock", FolderChangeKind.Created)]
    [InlineData(WatchKind.Repository, @"worktrees\feature\logs\HEAD", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, @"worktrees\feature\COMMIT_EDITMSG", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, @"worktrees\feature\locked.lock", FolderChangeKind.Created)]
    [InlineData(WatchKind.Repository, @"worktrees\feature\rebase-merge\done", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, "index", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, "index", FolderChangeKind.Renamed)]
    [InlineData(WatchKind.Repository, "index.lock", FolderChangeKind.Created)]
    [InlineData(WatchKind.Repository, "HEAD.lock", FolderChangeKind.Created)]
    [InlineData(WatchKind.Repository, "HEAD", FolderChangeKind.Deleted)]
    [InlineData(WatchKind.Repository, "ORIG_HEAD", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, "COMMIT_EDITMSG", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, "packed-refs.lock", FolderChangeKind.Created)]
    [InlineData(WatchKind.Repository, "packed-refs.new", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, "config.lock", FolderChangeKind.Created)]
    [InlineData(WatchKind.Repository, @"refs\heads\fix-123.lock", FolderChangeKind.Created)]
    [InlineData(WatchKind.Repository, @"refs\remotes\origin\HEAD.lock", FolderChangeKind.Deleted)]
    [InlineData(WatchKind.Repository, @"logs\HEAD", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, @"logs\refs\heads\fix-123", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Repository, @"objects\4f\0d6ab5", FolderChangeKind.Created)]
    [InlineData(WatchKind.Repository, "hooks", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Root, "Northwind.Billing", FolderChangeKind.Changed)]
    [InlineData(WatchKind.Root, @"Northwind.Billing\src", FolderChangeKind.Created)]
    public void IgnoreEverythingElse(WatchKind watch, string path, FolderChangeKind kind)
    {
        ChangeFilter.EffectOf(watch, new FolderChange(path, kind)).ShouldBe(ChangeEffect.None);
    }

    [Theory]
    [InlineData(WatchKind.ClaudeSessions)]
    [InlineData(WatchKind.ClaudeJobs)]
    [InlineData(WatchKind.Repository)]
    [InlineData(WatchKind.Root)]
    public void AlwaysCountAnOverflowBecauseChangesWereLost(WatchKind watch)
    {
        ChangeFilter.EffectOf(watch, new FolderChange(string.Empty, FolderChangeKind.Overflowed)).ShouldBe(ChangeEffect.Rescan);
    }
}
