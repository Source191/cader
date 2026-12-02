using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Launch;
using System.Diagnostics;

namespace Source191.Cader.Composition;

/// <summary>What the console and <c>cader here</c> both build once Claude Code and git are found.</summary>
internal sealed record LaunchParts(RequiredPrograms.Found Programs, ClaudeCli Claude, GitCli Git, LaunchService Launches, LaunchDrafts Drafts, LaunchProgress Progress, LaunchHold Hold, BaseFetches Fetches)
{
    // Claude Code and git, found once for the console and cader here; the sentence and exit code 1 when either cannot be run.
    public static async Task<int> RunAsync(SharedParts parts, TextWriter error, Func<LaunchParts, Task<int>> run)
    {
        switch (RequiredPrograms.Check(ClaudeExecutable.Locate(), parts.Programs.Locate("git")))
        {
            case RequiredPrograms.Found found:
                ClaudeCli claude = new(parts.Processes, found.Claude);
                GitCli git = new(parts.Processes, found.Git, TimeProvider.System);
                LaunchProgress progress = new();
                BaseFetches fetches = new(git, TimeProvider.System);
                LaunchService launchService = new(claude, git, new BaseUpdater(git, fetches), parts.Store, parts.Store, parts.Store, new WorktreeIncludeCopier(git), TimeProvider.System, progress, parts.Log);
                return await run(new LaunchParts(found, claude, git, launchService, new LaunchDrafts(parts.Store, TimeProvider.System, parts.Log), progress, new LaunchHold(), fetches));
            case RequiredPrograms.Missing missing:
                await error.WriteLineAsync(missing.Sentence);
                return 1;
            default:
                throw new UnreachableException();
        }
    }
}