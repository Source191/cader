using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Diagnostics;
using Source191.Cader.Adapters.Files;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Adapters.Packages;
using Source191.Cader.Adapters.Processes;
using Source191.Cader.Adapters.PullRequests;
using Source191.Cader.Adapters.State;
using Source191.Cader.Adapters.Terminal;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Detail;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Reporting;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.Tui;
using HandlerComposition = Source191.Cader.Application.Effects.Composition;

namespace Source191.Cader.ReadmeScene;

/// <summary>
/// The console as <c>ConsoleComposition</c> builds it, with the scene's parts in place of the machine's: Claude
/// Code, gh and az answered from the scene, the state, transcripts and crash file in the scene folder, the scene's
/// processes in the process table, no update check and no log. Git, Windows Terminal and PowerShell are real.
/// Untested wiring, like the tool project's composition root; keep it in step with <c>ConsoleComposition</c>.
/// </summary>
internal sealed class SceneHost(SceneFolders folders, Scene scene, ToolVersion version, ScenePlay play)
{
    /// <summary>The name <c>tools\New-ReadmeScreenshot.ps1</c> gives the scene's window with <c>wt -w</c>.</summary>
    public const string WindowName = "readme-scene";

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        TimeProvider clock = TimeProvider.System;
        string ownPath = Environment.ProcessPath ?? throw new InvalidOperationException("The scene host cannot find its own path.");
        ProgramLocator programs = ProgramLocator.ForCurrentUser();
        string wt = programs.Locate("wt") is ProgramLocation.Found terminalFound ? terminalFound.Path : throw new InvalidOperationException("Windows Terminal (wt.exe) is not on the PATH.");
        SceneExecutables executables = new(ownPath, Path.Combine(folders.Bin, "gh.exe"), Path.Combine(folders.Bin, "az.cmd"), wt, WindowName);
        SceneLayout layout = new(folders.Home);
        SceneListing listing = new(scene, layout, clock);
        WriteTranscripts(listing);

        JsonFileStore store = new(folders.State, clock);
        SceneProcessRegistry processRegistry = new(listing, new ProcessRegistry());
        DiagnosticLog log = new(clock, []);
        ProcessCounts processCounts = new();
        PerformanceCounts counts = new(processCounts, new RefreshCounts(clock, log), new StallCounts(), new DurationSample(), new OwnProcessMeter(processRegistry, Environment.ProcessId));
        RecordedProcessRunner realProcesses = new(new ProcessRunner(TimeSpan.FromSeconds(60)), log, processCounts, clock);
        SceneProcessRunner processes = new(listing, new ScenePullRequests(scene, clock), executables, realProcesses);
        string git = programs.Locate("git") is ProgramLocation.Found found ? found.Path : throw new InvalidOperationException("git is not on the PATH.");
        TerminalFragment fragment = TerminalFragment.ForCurrentUser(Path.Combine(folders.Bin, "logo.ico"));
        CrashFile crashFile = new(folders.State);

        ClaudeCli claude = new(processes, executables.Claude);
        GitCli gitCli = new(processes, git, TimeProvider.System);
        LaunchProgress progress = new();
        LaunchHold hold = new();
        BaseFetches fetches = new(gitCli, clock);
        LaunchService launches = new(claude, gitCli, new BaseUpdater(gitCli, fetches), store, store, store, new WorktreeIncludeCopier(gitCli), clock, progress, log);
        FolderPath home = FolderPath.From(folders.Home);
        CurrentSettings settings = await CurrentSettings.LoadAsync(store, home);
        ClaudeTranscripts transcripts = new(folders.ClaudeHome);
        Folders fileFolders = new();
        ClaudeVersionReport claudeVersion = await claude.VersionAsync(cancellationToken);
        Started start = Started.From(version, claudeVersion, Environment.OSVersion.Version, Environment.Version, Console.WindowWidth, Console.WindowHeight);

        await store.WriteAccountsAsync([.. scene.Accounts.Select(account => new KnownAccount(OrganisationId.From(account.OrganisationId), account.Email, account.Organisation, AccountLabel.From(account.Label)))]);
        foreach (DescribedSession described in listing.Descriptions())
        {
            await store.WriteDescriptionAsync(described);
        }

        using AccountCatalogue accounts = new(claude, store, clock);
        await accounts.LoadAsync();
        using PullRequestCatalogue pullRequests = new(
            gitCli,
            new PullRequestHosts(new GitHubPullRequests(processes, new ProgramLocation.Found(executables.GitHub)), new AzureDevOpsPullRequests(processes, new ProgramLocation.Found(executables.AzureDevOps))),
            clock,
            counts.Refreshes);
        ScreenClipboard clipboard = new();
        using WingetPackageVersions packageVersions = new(version, new HttpClientHandler());
        Announcements announcements = new();
        PackagedNotes packagedNotes = new(version, new PackagedReleaseNotes(folders.Bin), log);
        UpdateCheck updates = new(version, UpdateChannel.Stable, () => false, store, packageVersions, packagedNotes, announcements, clock);

        WindowsTerminal terminal = new(processes, fragment, programs.Locate("wt"), programs.Locate("pwsh"));
        Desktop desktop = new(processes, programs.Locate("pwsh"));
        EditorLocator editors = new(fileFolders, processes, EditorFolders.ForCurrentUser());
        DiagnosticLogFiles logFiles = new(Path.Combine(folders.State, "cader.log"));
        EffectPorts ports = new(claude, gitCli, processRegistry, transcripts, terminal, store, store, store, clock, clipboard, desktop, editors, fileFolders, crashFile, logFiles, store);
        TabScripts tabScripts = new(executables.Claude, ownPath, settings);
        // The scene never checks or updates: a hand install with neither winget nor PowerShell to update with.
        OwnProcess own = new(Environment.ProcessId, home, InstallKind.ByHand, UpdateChannel.Stable, FolderPath.From(AppContext.BaseDirectory), new ProgramLocation.Missing(), new ProgramLocation.Missing());
        EffectDispatcher dispatcher = HandlerComposition.Handlers(ports, launches, progress, hold, tabScripts, settings, accounts, own, log, Path.Combine(folders.State, "cader.log"), new WorktreeRemover(gitCli, store, fileFolders, settings, clock));

        ProblemReports reports = new(log, counts.Processes, crashFile, () => start, settings, clock);
        SessionTabs sessionTabs = new(store, processRegistry);
        WorktreeRemover remover = new(gitCli, store, fileFolders, settings, clock);
        DeleteSessionHandler deleteSession = new(claude, gitCli, store, store, sessionTabs, fileFolders, remover);
        RemoveWorktreeHandler removeWorktree = new(store, fileFolders, remover);
        LatestSessions latestSessions = new(claude);
        LatestWorktrees latestWorktrees = new();
        DialogEffects dialogs = new(
            new RepositoryCatalogue(fileFolders, settings), store, new TrustRecords(new ClaudeTrustRecords(Path.Combine(folders.Home, ".claude.json")), log), fileFolders, settings, new SolutionFinder(fileFolders), updates, InstallKind.Script, packagedNotes, deleteSession, removeWorktree, reports, processRegistry,
            new EditorPresets(new EditorLocator(fileFolders, processes, EditorFolders.ForCurrentUser())), clock, fetches, new SettingsReset(home), new TidyUpLines(gitCli, fileFolders, clock, latestWorktrees, latestSessions));

        ClaudeVersionWatch claudeWatch = new(Task.FromResult(claudeVersion));
        HeaderSettingsRow header = new(version, claudeWatch, updates, processRegistry, Environment.ProcessId);
        ScreenContext context = new(Wording.TabTitle, header.Rows, () => claudeWatch.Current, () => false, announcements.Take, clipboard, log, new Heartbeat(clock, GC.GetTotalPauseDuration, counts.Stalls, log), counts.Draws, new RunningEffects());
        FolderLabels folderLabels = new(settings, home);
        SessionRowEnricher enricher = new(gitCli, fileFolders, store, store, processRegistry, clock, transcripts, pullRequests, accounts);
        StaleRepositories stale = new();
        WorktreeInventory inventory = new(gitCli, fileFolders, settings, pullRequests, new OriginPruner(gitCli, clock, log), stale, clock, log);
        InstalledCopies copies = new(FolderPath.From(AppContext.BaseDirectory), InstallKind.ByHand, UpdateChannel.Stable, FolderPath.From(folders.State), FolderPath.From(folders.State), [], new Folders());
        SetupFactsReader setup = new(fragment, new TerminalSettings(Path.Combine(folders.State, "WindowsTerminal"), clock), new ClaudeSettings(folders.ClaudeHome), store, logFiles, new ClaudeFolder.Unset(FolderPath.From(folders.ClaudeHome)), copies, new PullRequestTools(new ProgramLocation.Missing(), new ProgramLocation.Missing()), store.ConfigFile, log);
        RefreshSchedule sessionsRefresh = new(() => settings.Value.SessionsRefresh, clock, hold);
        RefreshSchedule worktreesRefresh = new(() => settings.Value.WorktreesRefresh, clock, hold);

        // The scene's folders never change on their own, so its watches report nothing and the capture stays still.
        using ChangeWatches watches = new(new QuietFolders(), sessionsRefresh, worktreesRefresh, stale, log);
        latestSessions.StartFirst(cancellationToken);
        ConsoleLoads loads = new(latestSessions, enricher, inventory, setup, settings, fileFolders, accounts, counts.Refreshes, watches, new ClaudeFolder.Unset(FolderPath.From(folders.ClaudeHome)), latestWorktrees);
        loads.FollowChanges();

        SessionActivity activity = new(clock);
        RunningLoads listings = new();
        RunningLoads scans = new();
        ConsoleScreen screen = new(
            listings.Track<ViewInput>(loads.LoadSessionsAsync),
            listings,
            (scope, progress, token) => scans.Track<ViewInput>(tracked => loads.ScanWorktreesAsync(scope, progress, tracked))(token),
            scans,
            loads.ReadConfigAsync,
            loads.ConfigRowsWhileReading,
            new StateTransitionNotifier(Console.Out),
            activity,
            new DetailLoader(gitCli, store, activity, log),
            dialogs,
            dispatcher,
            clock,
            context,
            executables.Claude,
            folderLabels,
            sessionsRefresh,
            worktreesRefresh,
            progress);
        OwnTab ownTab = new(store, processRegistry, clock);
        TerminalConsole console = new(Console.Out, Wording.TabTitle);
        WhatsNewOnStart whatsNew = new(version, store, packagedNotes);
        ScreenLoop loop = new(screen, ownTab, console, new UpdateWatch(updates, clock, log), whatsNew, packagedNotes, announcements, log);

        Task keysPlayed = PlayAsync(new KeyPlayer(folders, processes, executables), cancellationToken);
        Task closed = QuitWhenAskedAsync(cancellationToken);
        int exitCode = await loop.RunAsync(Environment.ProcessId, cancellationToken);
        await keysPlayed;
        await closed;

        return exitCode;
    }

    // Esc closes anything open, then q quits the console; the tab's process exits 0 and Windows Terminal closes the tab.
    private async Task QuitWhenAskedAsync(CancellationToken cancellationToken)
    {
        while (!File.Exists(folders.CloseFile))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
        }

        ConsoleKeys.Press(NamedKey.Esc);
        await Task.Delay(TimeSpan.FromMilliseconds(300), cancellationToken);
        ConsoleKeys.Press(NamedKey.Esc);
        await Task.Delay(TimeSpan.FromMilliseconds(300), cancellationToken);
        ConsoleKeys.Type('q');
    }

    private async Task PlayAsync(KeyPlayer player, CancellationToken cancellationToken)
    {
        await player.PlayAsync(play.Setup, cancellationToken);
        if (play.FramesFolder.Length == 0 || !OperatingSystem.IsWindows())
        {
            await player.PlayAsync(play.Recorded, cancellationToken);
            return;
        }

        nint window = nint.Parse(await File.ReadAllTextAsync(folders.WindowFile, cancellationToken), System.Globalization.CultureInfo.InvariantCulture);
        Task recording = FrameRecorder.RecordAsync(window, play.FramesFolder, FrameSchedule.Animation.Offsets(KeyScript.Duration(play.Recorded)), cancellationToken);
        await player.PlayAsync(play.Recorded, cancellationToken);
        await recording;
    }

    // Enter opens a tab only for a session with a transcript; a session with a scene account gets the owner line the ACCOUNT column reads.
    private void WriteTranscripts(SceneListing listing)
    {
        string project = Path.Combine(folders.ClaudeHome, "projects", "readme-scene");
        Directory.CreateDirectory(project);
        IReadOnlyDictionary<string, string> owners = listing.Owners();
        foreach (string sessionId in listing.SessionIds())
        {
            string owner = owners.TryGetValue(sessionId, out string? organisation) ? $$"""{"type":"session-owner","organizationUuid":"{{organisation}}","sessionId":"{{sessionId}}"}""" + "\n" : string.Empty;
            File.WriteAllText(Path.Combine(project, $"{sessionId}.jsonl"), owner);
        }
    }

    /// <summary>Watches nothing: a scene's rows change only when its keys say so.</summary>
    private sealed class QuietFolders : IFolderChanges
    {
        public IDisposable Watch(FolderPath folder, bool subfolders, Action<FolderChange> changed) => new Quiet();

        private sealed class Quiet : IDisposable
        {
            public void Dispose()
            {
                // Nothing was watched, so nothing is released.
            }
        }
    }
}