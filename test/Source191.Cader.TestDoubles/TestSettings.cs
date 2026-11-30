using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.TestDoubles;

/// <summary>Settings for tests: the given roots with every other setting at its default, held in memory.</summary>
public static class TestSettings
{
    public static FolderPath Home { get; } = FolderPath.From(@"C:\Users\me");

    /// <summary>Where the diagnostic log is written in the tests' made-up state folder.</summary>
    public static string DiagnosticLogFile { get; } = Home.Combine(Path.Combine("AppData", "Local", "Cader", "cader.log")).Value;
    public static ClaudeFolder DefaultClaudeFolder { get; } = new ClaudeFolder.Unset(Home.Combine(".claude"));

    /// <summary>The install script's copy, with no other on the machine.</summary>
    public static InstalledCopies Copies { get; } = new(Home.Combine(@"AppData\Local\Programs\Cader"), InstallKind.Script, UpdateChannel.Stable, Home.Combine(@"AppData\Local"), FolderPath.From(@"C:\Program Files"), [], new FakeFolders());

    /// <summary>gh found and az missing.</summary>
    public static PullRequestTools Tools { get; } = new(new ProgramLocation.Found(FolderPath.From(@"C:\Program Files").Combine(@"GitHub CLI\gh.exe").Value), new ProgramLocation.Missing());

    public static SetupState GitHubCli { get; } = new SetupState.At(FolderPath.From(@"C:\Program Files").Combine(@"GitHub CLI\gh.exe").Value);

    public static SetupState AzureCli { get; } = new SetupState.NotFound();

    public static SetupState.ThisCopy ThisCopy { get; } = Copies.Read();

    public static Settings For(params string[] roots) => Settings.Resolve([.. roots.Select(root => FolderPath.From(root))], new WorktreeRootChoice.BesideFirstRoot(), EditorChoice.VsCode, WorktreeBase.RemoteDefault, Home, checkForUpdates: Settings.ChecksForUpdatesWhenUnset, defaultPlace: Settings.PlaceWhenUnset, diagnosticLog: Settings.DiagnosticLogWhenUnset, beforeBranching: Settings.BeforeBranchingWhenUnset, sessionsRefresh: Settings.SessionsRefreshWhenUnset, worktreesRefresh: Settings.WorktreesRefreshWhenUnset);

    public static Settings For(string[] roots, string worktreeRoot, WorktreeBase defaultBase = WorktreeBase.RemoteDefault) => Settings.Resolve([.. roots.Select(root => FolderPath.From(root))], new WorktreeRootChoice.At(FolderPath.From(worktreeRoot)), EditorChoice.VsCode, defaultBase, Home, checkForUpdates: Settings.ChecksForUpdatesWhenUnset, defaultPlace: Settings.PlaceWhenUnset, diagnosticLog: Settings.DiagnosticLogWhenUnset, beforeBranching: Settings.BeforeBranchingWhenUnset, sessionsRefresh: Settings.SessionsRefreshWhenUnset, worktreesRefresh: Settings.WorktreesRefreshWhenUnset);

    public static CurrentSettings Current(params string[] roots) => new(For(roots), new InMemoryState());

    public static CurrentSettings Current(Settings settings) => new(settings, new InMemoryState());
}