using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>What the worktree scan fixtures share to script git: a repository's worktree listing and branch listing, in git's own output formats.</summary>
internal static class ScriptedGit
{
    public const string Email = "me@northwind.example";
    public const string TipAt = "2026-11-10T09:00:00+00:00";

    public const string MainOnMainAndFix123InItsWorktree = "worktree C:/Users/me/source/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n\nworktree C:/Users/me/source/repos/Northwind.Orders-fix-123\nHEAD b\nbranch refs/heads/fix-123\n";

    public static string Local(string name, string upstream, string track = "", string email = Email, string tipAt = TipAt) => $"refs/heads/{name}\0{upstream}\0{track}\0{tipAt}\0<{email}>\0\n";

    public static string Origin(string name, string email = Email) => $"refs/remotes/origin/{name}\0\0\0{TipAt}\0<{email}>\0\n";

    /// <summary>Whether the run is that repository's worktree listing.</summary>
    public static bool IsListingOf(ProcessRequest request, string repository) => request.Arguments[0] == "worktree" && request.WorkingDirectory == new WorkingFolder.At(repository);

    /// <summary>Answers that repository's branch listing with these refs.</summary>
    public static FakeProcessRunner AnswerBranches(this FakeProcessRunner processes, string repository, params string[] refs) =>
        processes.Answer(request => request.WorkingDirectory == new WorkingFolder.At(repository) && request.Arguments.Count > 0 && request.Arguments[0] == "for-each-ref", new ProcessResult(0, string.Concat(refs), string.Empty));
}