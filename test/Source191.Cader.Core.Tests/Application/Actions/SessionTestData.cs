using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Actions;

/// <summary>The rows and canned git answers the session handler tests share.</summary>
internal static class SessionTestData
{
    public const string Claude = @"C:\Users\me\.local\bin\claude.exe";
    public const string Repository = @"C:\repos\Northwind.Orders";
    public const string Worktree = @"C:\repos\Northwind.Orders-fix-123";

    /// <summary>Every git question answered as for a clean, merged worktree of Northwind.Orders, and no session listed.</summary>
    public static FakeProcessRunner Processes()
    {
        return new FakeProcessRunner()
            .AnswerAll(new ProcessResult(0, string.Empty, string.Empty))
            .Answer(request => request.Arguments.Contains("agents"), new ProcessResult(0, "[]", string.Empty))
            .Answer(request => request.Arguments.Contains("--porcelain") && request.Arguments.Contains("list"), new ProcessResult(0, "worktree C:/repos/Northwind.Orders\nHEAD a\nbranch refs/heads/main\n\nworktree C:/repos/Northwind.Orders-fix-123\nHEAD b\nbranch refs/heads/fix-123\n", string.Empty))
            .Answer(request => request.Arguments.Contains("status"), new ProcessResult(0, string.Empty, string.Empty))
            .Answer(request => request.Arguments.Contains("rev-list"), new ProcessResult(0, "0\n", string.Empty))
            .Answer(request => request.Arguments.Contains("symbolic-ref"), new ProcessResult(0, "origin/main\n", string.Empty))
            .Answer(request => request.Arguments.Contains("merge-base"), new ProcessResult(0, string.Empty, string.Empty));
    }

    /// <summary>A live session tab for the <see cref="Job"/> session (sess-1), its shell running as the given process.</summary>
    public static async Task<TabRegistration> LiveTabAsync(InMemoryState store, FakeProcessRegistry registry, int shell, TabColour? colour = null)
    {
        DateTimeOffset started = Fixtures.Noon.AddMinutes(-5);
        TabRegistration tab = TabRegistration.Pending(new TabOwner.ForSession(SessionId.From("sess-1")), colour ?? TabPalette.Default[0], started).ClaimedBy(shell, started);
        registry.Running(shell, started);
        await store.WriteTabAsync(tab);

        return tab;
    }

    /// <summary>A plain claude session in some tab, session id sess-9.</summary>
    public static Session.Interactive Terminal(string name, int processId, DisplayState? state = null)
    {
        return new Session.Interactive(SessionId.From("sess-9"), Listed.Of(name), FolderPath.From(Repository), Fixtures.Noon, state ?? DisplayState.Idle, processId);
    }

    /// <summary>A supervised session named fix-123, job 81cdb0f9, session id sess-1.</summary>
    public static Session.Background Job(string directory, DisplayState? state = null)
    {
        return new Session.Background(SessionId.From("sess-1"), JobId.From("81cdb0f9"), Listed.As("fix-123"), FolderPath.From(directory), Fixtures.Noon, state ?? DisplayState.Working, new JobProcess.None());
    }

    /// <summary>The <see cref="Terminal"/> session as a row on main.</summary>
    public static SessionRow Interactive(string name, int processId, DisplayState? state = null)
    {
        return new SessionRow(Terminal(name, processId, state), new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(Repository)), new Head.OnBranch(BranchName.From("main")), new LiveTab.None(), HasTranscript: true);
    }

    /// <summary>The <see cref="Job"/> session as a row, on its own branch in a worktree or on main.</summary>
    public static SessionRow Background(string directory, bool isWorktree, DisplayState? state = null)
    {
        return new SessionRow(Job(directory, state), new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(Repository)), new Head.OnBranch(BranchName.From(isWorktree ? "fix-123" : "main")), new LiveTab.None(), HasTranscript: true);
    }
}