using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Files;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Adapters.Packages;
using Source191.Cader.Adapters.Processes;
using Source191.Cader.Adapters.PullRequests;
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

namespace Source191.Cader.Composition;

/// <summary>The console: every tab, dialog and key handler, built once Claude Code and git are found.</summary>
internal static class ConsoleComposition
{
    public static async Task<int> RunAsync(SharedParts parts, LaunchParts launch, CancellationToken cancellationToken)
    {
        // The counts go to the log every 10 minutes, and reach the log file while that setting is on; disposed as this returns, before the crash
        // recorder's exit write.
        using PeriodicCounts periodicCounts = new(TimeProvider.System, parts.Log, parts.Counts);
        FolderPath home = FolderPath.From(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        CurrentSettings settings = await CurrentSettings.LoadAsync(parts.Store, home);
        parts.LogSwitch.PointAt(() => settings.Value.DiagnosticLog);
        // Before the screen loop records this run, so a file without the setting is decided by whether Cader ran before.
        await new TabProfileDecision(parts.Store, parts.Store, settings, parts.Log).DecideAsync();
        ClaudeTranscripts transcripts = new(parts.ClaudeFolder.Folder.Value);
        Folders folders = new();

        // Claude Code's version, remembered or read on a pool thread with no limit but the child program's, and the first
        // sessions listing start before the rest of start-up, so both overlap it and the screen never waits for either.
        ClaudeVersionWatch claudeVersion = await new ClaudeVersionMemory(parts.Store, folders, launch.Claude, launch.Programs.Claude).RecallAsync(cancellationToken);
        LatestSessions latestSessions = new(launch.Claude);
        latestSessions.StartFirst(cancellationToken);
        // The latest scan's rows, published by every scan, for the tidy-up dialog either tab opens.
        LatestWorktrees latestWorktrees = new();
        // Descriptions of sessions long gone, forgotten after the first listing; never awaited, and a failure is only logged.
        _ = new SessionDescriptionPruning(parts.Store, TimeProvider.System, parts.Log).AfterTheFirstListingAsync(latestSessions, cancellationToken);
        StartFacts start = parts.StartFacts();
        // Recorded once the version is known, or after five seconds without it; it never throws, and the console does not wait for it as it closes.
        _ = start.RecordAsync(claudeVersion, TimeProvider.System);
        PullRequestTools tools = new(parts.Programs.Locate("gh"), AzureCliExecutable.Locate(PathFolders.ForCurrentUser()));
        using PullRequestCatalogue pullRequests = PullRequests(parts, launch.Git, tools);
        using AccountCatalogue accounts = new(launch.Claude, parts.Store, TimeProvider.System);
        await accounts.LoadAsync();
        ScreenClipboard clipboard = new();
        // How this copy was installed, from the folder it really runs from (winget's link followed) and its version, decides
        // where the update check asks, which releases it follows and what U does.
        FolderPath program = FolderPath.From(parts.OwnFolder);
        FolderPath localAppData = FolderPath.From(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        FolderPath programFiles = FolderPath.From(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
        InstallKind installed = InstallKinds.Of(program, parts.Version, localAppData, programFiles);
        UpdateChannel channel = UpdateChannels.Of(installed, program, folders);
        InstalledCopies copies = new(program, installed, channel, localAppData, programFiles, PathFolders.ForCurrentUser(), folders);
        using WingetPackageVersions wingetVersions = new(parts.Version, new HttpClientHandler());
        using GitHubReleaseVersions releaseVersions = new(parts.Version, channel, new HttpClientHandler());
        IPackageVersions packageVersions = UpdateSources.For(installed) switch
        {
            UpdateSource.WingetCommunity => wingetVersions,
            UpdateSource.GitHubReleases => releaseVersions,
        };
        string updateCheckOptOut = Environment.GetEnvironmentVariable(UpdateCheckOptOut.VariableName) ?? string.Empty;
        UpdateCheckSwitch updateSwitch = new(settings, updateCheckOptOut);
        PackagedReleaseNotes packagedReleaseNotes = new(parts.OwnFolder);
        PackagedNotes packagedNotes = new(parts.Version, packagedReleaseNotes, parts.Log);
        Announcements announcements = new();
        UpdateCheck updates = new(parts.Version, channel, updateSwitch.IsOn, parts.Store, packageVersions, packagedNotes, announcements, TimeProvider.System);
        OwnProcess own = new(Environment.ProcessId, home, installed, channel, program, parts.Programs.Locate("winget"), parts.Programs.Locate("pwsh"));
        EffectDispatcher dispatcher = Dispatcher(parts, launch, settings, accounts, own, transcripts, folders, clipboard);

        DialogEffects dialogs = Dialogs(parts, launch, settings, folders, updates, packagedNotes, own, start, home, new TidyUpLines(launch.Git, folders, TimeProvider.System, latestWorktrees, latestSessions));
        ScreenContext context = Context(parts, claudeVersion, updates, announcements, clipboard);
        FolderLabels folderLabels = new(settings, home);
        RefreshSchedule sessionsRefresh = new(() => settings.Value.SessionsRefresh, TimeProvider.System, launch.Hold);
        RefreshSchedule worktreesRefresh = new(() => settings.Value.WorktreesRefresh, TimeProvider.System, launch.Hold);

        // The watches mark the repositories whose layouts changed and the scan reads only those again.
        StaleRepositories stale = new();

        // Disposed as this returns, after the console has closed; changes reach the schedules on pool threads until then.
        using ChangeWatches watches = new(new FolderChanges(), sessionsRefresh, worktreesRefresh, stale, parts.Log);
        ConsoleLoads loads = Loads(parts, launch, settings, folders, transcripts, pullRequests, accounts, stale, watches, latestSessions, latestWorktrees, copies, tools);
        loads.FollowChanges();
        ConsoleScreen consoleScreen = Screen(parts, launch, loads, context, dialogs, dispatcher, folderLabels, sessionsRefresh, worktreesRefresh);
        OwnTab ownTab = new(parts.Store, parts.ProcessRegistry, TimeProvider.System);
        TerminalConsole console = new(Console.Out, Wording.TabTitle);
        WhatsNewOnStart whatsNew = new(parts.Version, parts.Store, packagedNotes);
        ScreenLoop loop = new(consoleScreen, ownTab, console, new UpdateWatch(updates, TimeProvider.System, parts.Log), whatsNew, packagedNotes, announcements, parts.Log);

        return await loop.RunAsync(Environment.ProcessId, cancellationToken);
    }

    private static PullRequestCatalogue PullRequests(SharedParts parts, GitCli git, PullRequestTools tools)
    {
        GitHubPullRequests gitHub = new(parts.Processes, tools.GitHub);
        AzureDevOpsPullRequests azureDevOps = new(parts.Processes, tools.Azure);

        return new PullRequestCatalogue(git, new PullRequestHosts(gitHub, azureDevOps), TimeProvider.System, parts.Counts.Refreshes);
    }

    private static EffectDispatcher Dispatcher(
        SharedParts parts,
        LaunchParts launch,
        CurrentSettings settings,
        AccountCatalogue accounts,
        OwnProcess own,
        ClaudeTranscripts transcripts,
        Folders folders,
        ScreenClipboard clipboard)
    {
        WindowsTerminal terminal = new(parts.Processes, parts.TerminalFragment, parts.Programs.Locate("wt"), parts.Programs.Locate("pwsh"));
        Desktop desktop = new(parts.Processes, parts.Programs.Locate("pwsh"));
        EditorLocator editors = new(folders, parts.Processes, EditorFolders.ForCurrentUser());
        EffectPorts ports = new(
            launch.Claude, launch.Git, parts.ProcessRegistry, transcripts, terminal, parts.Store, parts.Store, parts.Store,
            TimeProvider.System, clipboard, desktop, editors, folders, parts.CrashFile, parts.LogFiles, parts.Store);
        TabScripts tabScripts = new(launch.Programs.Claude, parts.ConsoleExecutable, settings);

        return HandlerComposition.Handlers(ports, launch.Launches, launch.Progress, launch.Hold, tabScripts, settings, accounts, own, parts.Log, parts.LogFile, new WorktreeRemover(launch.Git, parts.Store, folders, settings, TimeProvider.System));
    }

    private static DialogEffects Dialogs(
        SharedParts parts, LaunchParts launch, CurrentSettings settings, Folders folders, UpdateCheck updates, PackagedNotes packagedNotes, OwnProcess own, StartFacts start, FolderPath home, TidyUpLines tidyUpLines)
    {
        ProblemReports reports = new(parts.Log, parts.Counts.Processes, parts.CrashFile, () => start.Current, settings, TimeProvider.System);
        SessionTabs sessionTabs = new(parts.Store, parts.ProcessRegistry);
        WorktreeRemover remover = new(launch.Git, parts.Store, folders, settings, TimeProvider.System);
        DeleteSessionHandler deleteSession = new(launch.Claude, launch.Git, parts.Store, parts.Store, sessionTabs, folders, remover);
        RemoveWorktreeHandler removeWorktree = new(parts.Store, folders, remover);
        RepositoryCatalogue repositories = new(folders, settings);
        SolutionFinder solutions = new(folders);
        EditorPresets presets = new(new EditorLocator(folders, parts.Processes, EditorFolders.ForCurrentUser()));

        return new DialogEffects(
            repositories, parts.Store, new TrustRecords(new ClaudeTrustRecords(parts.ClaudeFolder.SettingsFile(home)), parts.Log), folders, settings, solutions, updates, own.Kind, packagedNotes, deleteSession, removeWorktree, reports, parts.ProcessRegistry, presets, TimeProvider.System, launch.Fetches, new SettingsReset(home), tidyUpLines);
    }

    private static ScreenContext Context(SharedParts parts, ClaudeVersionWatch claudeVersion, UpdateCheck updates, Announcements announcements, ScreenClipboard clipboard)
    {
        HeaderSettingsRow header = new(parts.Version, claudeVersion, updates, parts.ProcessRegistry, Environment.ProcessId);

        Heartbeat heartbeat = new(TimeProvider.System, GC.GetTotalPauseDuration, parts.Counts.Stalls, parts.Log);

        return new ScreenContext(Wording.TabTitle, header.Rows, () => claudeVersion.Current, () => updates.Status is UpdateStatus.Available, announcements.Take, clipboard, parts.Log, heartbeat, parts.Counts.Draws, new RunningEffects());
    }

    private static ConsoleLoads Loads(
        SharedParts parts,
        LaunchParts launch,
        CurrentSettings settings,
        Folders folders,
        ClaudeTranscripts transcripts,
        PullRequestCatalogue pullRequests,
        AccountCatalogue accounts,
        StaleRepositories stale,
        ChangeWatches watches,
        LatestSessions latestSessions,
        LatestWorktrees latestWorktrees,
        InstalledCopies copies,
        PullRequestTools tools)
    {
        SessionRowEnricher enricher = new(launch.Git, folders, parts.Store, parts.Store, parts.ProcessRegistry, TimeProvider.System, transcripts, pullRequests, accounts);
        WorktreeInventory inventory = new(launch.Git, folders, settings, pullRequests, new OriginPruner(launch.Git, TimeProvider.System, parts.Log), stale, TimeProvider.System, parts.Log);
        SetupFactsReader setup = new(parts.TerminalFragment, parts.TerminalSettings, new ClaudeSettings(parts.ClaudeFolder.Folder.Value), parts.Store, parts.LogFiles, parts.ClaudeFolder, copies, tools, parts.Store.ConfigFile, parts.Log);

        // The Sessions tab's listing is held for the worktrees scan, which waits for the first and runs none of its own.
        return new ConsoleLoads(latestSessions, enricher, inventory, setup, settings, folders, accounts, parts.Counts.Refreshes, watches, parts.ClaudeFolder, latestWorktrees);
    }

    private static ConsoleScreen Screen(
        SharedParts parts,
        LaunchParts launch,
        ConsoleLoads loads,
        ScreenContext context,
        DialogEffects dialogs,
        EffectDispatcher dispatcher,
        FolderLabels folderLabels,
        RefreshSchedule sessionsRefresh,
        RefreshSchedule worktreesRefresh)
    {
        StateTransitionNotifier notifier = new(Console.Out);
        SessionActivity activity = new(TimeProvider.System);
        DetailLoader details = new(launch.Git, parts.Store, activity, parts.Log);
        RunningLoads listings = new();
        RunningLoads scans = new();
        Func<LoadScope, IProgress<ViewInput>, CancellationToken, Task<ViewInput>> scanWorktrees = (scope, progress, token) => scans.Track<ViewInput>(tracked => loads.ScanWorktreesAsync(scope, progress, tracked))(token);

        return new ConsoleScreen(
            listings.Track<ViewInput>(loads.LoadSessionsAsync),
            listings,
            scanWorktrees,
            scans,
            loads.ReadConfigAsync,
            loads.ConfigRowsWhileReading,
            notifier,
            activity,
            details,
            dialogs,
            dispatcher,
            TimeProvider.System,
            context,
            launch.Programs.Claude,
            folderLabels,
            sessionsRefresh,
            worktreesRefresh,
            launch.Progress);
    }
}