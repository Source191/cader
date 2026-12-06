using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class WordingOfScreensShould
{
    [Fact]
    public void TitleTheTabWithTheName()
    {
        Wording.TabTitle.ShouldBe("Cader");
    }

    [Theory]
    [InlineData(DialogName.Keys, "Cader (Keys)")]
    [InlineData(DialogName.NewSession, "Cader (New session)")]
    [InlineData(DialogName.Rename, "Cader (Rename)")]
    [InlineData(DialogName.Settings, "Cader (Settings)")]
    [InlineData(DialogName.FolderPicker, "Cader (Browse)")]
    [InlineData(DialogName.FilePicker, "Cader (Choose editor)")]
    [InlineData(DialogName.DeleteSession, "Cader (Delete session)")]
    [InlineData(DialogName.DeleteBranch, "Cader (Delete branch)")]
    [InlineData(DialogName.CloseEmpty, "Cader (Close empty)")]
    [InlineData(DialogName.ForceRemove, "Cader (Force remove)")]
    [InlineData(DialogName.ForceDeleteBranch, "Cader (Force delete)")]
    [InlineData(DialogName.OpenSolution, "Cader (Open solution)")]
    [InlineData(DialogName.WhatsNew, "Cader (What's new)")]
    [InlineData(DialogName.Memory, "Cader (Memory)")]
    [InlineData(DialogName.ProblemReport, "Cader (Report a problem)")]
    [InlineData(DialogName.ClearLog, "Cader (Clear log)")]
    [InlineData(DialogName.AccountLabel, "Cader (Rename account)")]
    [InlineData(DialogName.Description, "Cader (Describe)")]
    [InlineData(DialogName.RefreshChange, "Cader (Refresh)")]
    [InlineData(DialogName.ResetSettings, "Cader (Reset)")]
    [InlineData(DialogName.Quit, "Cader (Quit)")]
    [InlineData(DialogName.UntrustedStart, "Cader (Not trusted)")]
    public void NameEachDialogInTheTabTitle(DialogName dialog, string title)
    {
        Wording.TabTitleDuring(dialog).ShouldBe(title);
    }

    [Theory]
    [InlineData(DisplayStateKind.NeedsInput, "◐")]
    [InlineData(DisplayStateKind.Working, "●")]
    [InlineData(DisplayStateKind.Idle, "○")]
    [InlineData(DisplayStateKind.Completed, "✓")]
    [InlineData(DisplayStateKind.Failed, "✗")]
    [InlineData(DisplayStateKind.Stopped, "■")]
    [InlineData(DisplayStateKind.Unknown, "?")]
    public void GiveEveryStateAGlyph(DisplayStateKind kind, string glyph)
    {
        Wording.StateGlyph(kind).ShouldBe(glyph);
    }

    [Theory]
    [InlineData(WorktreeHealthKind.Ok, "✓")]
    [InlineData(WorktreeHealthKind.Locked, "◆")]
    [InlineData(WorktreeHealthKind.Orphan, "△")]
    [InlineData(WorktreeHealthKind.Broken, "✗")]
    [InlineData(WorktreeHealthKind.Empty, "□")]
    [InlineData(WorktreeHealthKind.Elsewhere, "↗")]
    [InlineData(WorktreeHealthKind.Branch, "⑂")]
    [InlineData(WorktreeHealthKind.Origin, "○")]
    public void GiveEveryHealthItsOwnGlyph(WorktreeHealthKind kind, string glyph)
    {
        Wording.HealthGlyph(kind).ShouldBe(glyph);
    }

    [Theory]
    [InlineData(WorktreeHealthKind.Ok, "✓ ok")]
    [InlineData(WorktreeHealthKind.Locked, "◆ locked")]
    [InlineData(WorktreeHealthKind.Orphan, "△ orphan")]
    [InlineData(WorktreeHealthKind.Broken, "✗ broken")]
    [InlineData(WorktreeHealthKind.Empty, "□ empty")]
    [InlineData(WorktreeHealthKind.Elsewhere, "↗ elsewhere")]
    [InlineData(WorktreeHealthKind.Branch, "⑂ branch")]
    [InlineData(WorktreeHealthKind.Origin, "○ origin")]
    public void WriteTheHealthCellAsGlyphAndWord(WorktreeHealthKind kind, string cell)
    {
        Wording.HealthCell(kind).ShouldBe(cell);
    }

    [Fact]
    public void AllocateNothingForAHealthsWord()
    {
        WorktreeHealthKind[] kinds = Enum.GetValues<WorktreeHealthKind>();

        Allocations.Of(() => Array.ForEach(kinds, kind => _ = Wording.HealthWord(kind))).ShouldBe(0);
    }

    [Fact]
    public void GiveNoTwoHealthsTheSameGlyph()
    {
        WorktreeHealthKind[] kinds = Enum.GetValues<WorktreeHealthKind>();

        kinds.Select(Wording.HealthGlyph).Distinct().Count().ShouldBe(kinds.Length);
    }

    [Fact]
    public void HaveATabTitleOfItsOwnForEveryDialog()
    {
        string[] titles = [.. Enum.GetValues<DialogName>().Select(Wording.TabTitleDuring)];

        titles.ShouldAllBe(title => title.StartsWith("Cader (", StringComparison.Ordinal) && title.EndsWith(')') && title.Length > "Cader ()".Length);
        titles.ShouldBeUnique();
    }

    [Theory]
    [InlineData(0, "0 MB")]
    [InlineData(29, "29 MB")]
    [InlineData(903, "903 MB")]
    [InlineData(999, "999 MB")]
    [InlineData(1000, "1.0 GB")]
    [InlineData(1234, "1.2 GB")]
    [InlineData(12595, "12.3 GB")]
    public void WriteMemoryInWholeMegabytesThenGigabytesToOneDecimal(long megabytes, string expected)
    {
        Wording.Memory(MemorySize.FromMegabytes(megabytes)).ShouldBe(expected);
    }

    [Fact]
    public void KeepEveryKeyNameWithinTheKeyColumnsMinimumWidth()
    {
        IEnumerable<KeyHelp> every = Wording.SessionsKeys.Concat(Wording.WorktreesKeys).Concat(Wording.ConfigKeys);

        every.ShouldAllBe(help => help.HelpKey.Length <= 6, "the help's key column is seven cells wide at least, so a longer key name is what first widens it");
    }

    [Fact]
    public void SayDAndCapitalDDeleteABranchRowsBranch()
    {
        KeyHelp remove = Wording.WorktreesKeys.Single(help => help.Press == Key.Of('d'));
        KeyHelp force = Wording.WorktreesKeys.Single(help => help.Press == Key.Of('D'));

        remove.Line.ShouldBe("remove or delete (refused if work is lost)");
        remove.Tip.ShouldBe("Remove this worktree or delete a branch row's branch; refused if work is lost.");
        force.Line.ShouldBe("force remove or delete after typing its name");
        force.Tip.ShouldBe("Remove this worktree or delete a branch row's branch, whatever it holds.");
    }

    [Fact]
    public void CountOneRowOfTheSecondKindInTheSingular()
    {
        TableTitle onlyBranch = new("worktree", 1, 1, string.Empty, null) { Apart = new TitleCount(1, "branch", "branches") };
        TableTitle oneOfEach = new("worktree", 2, 2, string.Empty, null) { Apart = new TitleCount(1, "branch", "branches") };

        Wording.Describe(onlyBranch).ShouldBe("1 branch");
        Wording.Describe(oneOfEach).ShouldBe("1 worktree, 1 branch");
    }

    [Fact]
    public void RoundMemoryToTheNearestMegabyte()
    {
        Wording.Memory(MemorySize.FromBytes(29 * MemorySize.BytesPerMegabyte + 600_000)).ShouldBe("30 MB");
    }

    [Fact]
    public void WriteTheVersionsOnTheOneSettingsRow()
    {
        IReadOnlyList<TextPart> row = Wording.SettingsRow(new ToolVersion("0.18.0"), new ClaudeCodeVersion.Reported("2.1.310"), new UpdateStatus.UpToDate(ReleaseVersions.Version("0.18.0")), MemorySize.FromMegabytes(35));

        row.ShouldBe([new TextPart("Cader ", TextTone.Orange), new TextPart("0.18.0 (35 MB)", TextTone.Plain), new TextPart(" · ", TextTone.Grey), new TextPart("Claude ", TextTone.Orange), new TextPart("2.1.310", TextTone.Plain)]);
    }

    [Fact]
    public void WriteTheClaudeVersionAsBeingReadUntilItArrives()
    {
        IReadOnlyList<TextPart> row = Wording.SettingsRow(new ToolVersion("0.18.0"), new ClaudeCodeVersion.BeingRead(), new UpdateStatus.UpToDate(ReleaseVersions.Version("0.18.0")), MemorySize.FromMegabytes(35));

        row.ShouldBe([new TextPart("Cader ", TextTone.Orange), new TextPart("0.18.0 (35 MB)", TextTone.Plain), new TextPart(" · ", TextTone.Grey), new TextPart("Claude ", TextTone.Orange), new TextPart("reading", TextTone.Plain)]);
    }

    [Fact]
    public void DrawTheUpdateNoticeInAmber()
    {
        UpdateStatus update = new UpdateStatus.Available(ReleaseVersions.Version("0.18.0"), ReleaseVersions.Version("0.19.0"));

        IReadOnlyList<TextPart> row = Wording.SettingsRow(new ToolVersion("0.18.0"), new ClaudeCodeVersion.Reported("2.1.310"), update, MemorySize.FromMegabytes(35));

        row.ShouldBe(
        [
            new TextPart("Cader ", TextTone.Orange), new TextPart("0.18.0 (35 MB; ", TextTone.Plain), new TextPart("0.19.0 available, U to update", TextTone.Amber), new TextPart(")", TextTone.Plain),
            new TextPart(" · ", TextTone.Grey), new TextPart("Claude ", TextTone.Orange), new TextPart("2.1.310", TextTone.Plain),
        ]);
    }

    [Theory]
    [InlineData("0.18.0", "2.1.310", true, false, "Cader 0.18.0 (35 MB; 0.19.0 available, U to update) · Claude 2.1.310")]
    [InlineData("0.5.0-local", null, false, false, "Cader 0.5.0-local (35 MB) · Claude unknown")]
    [InlineData("0.18.0", "2.1.302", false, true, "Cader 0.18.0 (35 MB) · Claude 2.1.302 (below 2.1.309, update Claude Code)")]
    public void KeepTheNoticeAndTheWarningOnTheSettingsRow(string tool, string? claude, bool updateAvailable, bool belowMinimum, string expected)
    {
        ClaudeCodeVersion version = (claude, belowMinimum) switch
        {
            (null, _) => new ClaudeCodeVersion.Unknown(),
            (_, true) => new ClaudeCodeVersion.BelowMinimum(ReleaseVersions.Version(claude), ReleaseVersions.Version("2.1.309")),
            _ => new ClaudeCodeVersion.Reported(claude),
        };
        UpdateStatus update = updateAvailable ? new UpdateStatus.Available(ReleaseVersions.Version("0.18.0"), ReleaseVersions.Version("0.19.0")) : new UpdateStatus.UpToDate(ReleaseVersions.Version("0.18.0"));

        Text(Wording.SettingsRow(new ToolVersion(tool), version, update, MemorySize.FromMegabytes(35))).ShouldBe(expected);
    }

    [Fact]
    public void TitleTheTabsWithoutCounts()
    {
        Wording.TabTitleFor(ConsoleTab.Sessions).ShouldBe("Sessions");
        Wording.TabTitleFor(ConsoleTab.Worktrees).ShouldBe("Worktrees");
        Wording.TabTitleFor(ConsoleTab.Config).ShouldBe("Config");
    }

    [Fact]
    public void CountTheSettingsAndTheSetupLeftToDo()
    {
        SetupFacts facts = new(TestSettings.ThisCopy, new SetupState.At(@"C:\Users\me\AppData\Local\Cader\config.json"), new SetupState.Folder(TestSettings.DefaultClaudeFolder), new SetupState.LogFile(new FakeDiagnosticLogFiles().WithCurrent(300).Read()), new SetupState.NotSetUp(), new SetupState.Enabled(), TestSettings.GitHubCli, TestSettings.AzureCli, new SetupState.Never());

        Wording.ConfigCounts(ConfigRows.For(Roots(@"C:\Users\me\source\repos", @"D:\work"), facts, [])).ShouldBe([new TextPart("11 settings", TextTone.Plain), new TextPart("1 to set up", TextTone.Amber)]);
        Wording.ConfigCounts(ConfigRows.For(Roots(@"C:\Users\me\source\repos"), facts with { TerminalProfiles = new SetupState.Enabled() }, [])).ShouldBe([new TextPart("10 settings", TextTone.Plain)]);
        Wording.ConfigCounts(ConfigRows.For(Roots(@"C:\Users\me\source\repos"), facts with { TerminalProfiles = new SetupState.HiddenByTerminal(@"C:\Users\me\AppData\Local\Microsoft\Windows Terminal\Fragments\Cader\cader.json") }, [])).ShouldBe([new TextPart("10 settings", TextTone.Plain), new TextPart("1 to set up", TextTone.Amber)]);
    }

    [Fact]
    public void DescribeTableTitles()
    {
        Wording.Describe(new TableTitle("session", Shown: 7, Total: 7, Filter: string.Empty, Selected: "fix-123")).ShouldBe("7 sessions, selected: fix-123");
        Wording.Describe(new TableTitle("session", Shown: 2, Total: 7, Filter: "templates", Selected: "templates-sync")).ShouldBe("2 of 7 sessions match \"templates\", selected: templates-sync");
        Wording.Describe(new TableTitle("session", Shown: 1, Total: 1, Filter: string.Empty, Selected: "fix-123")).ShouldBe("1 session, selected: fix-123");
        Wording.Describe(new TableTitle("session", Shown: 0, Total: 0, Filter: string.Empty, Selected: null)).ShouldBe("0 sessions");
        Wording.Describe(new TableTitle("worktree", Shown: 12, Total: 12, Filter: string.Empty, Selected: "Northwind.Orders-fix-123")).ShouldBe("12 worktrees, selected: Northwind.Orders-fix-123");
    }

    [Fact]
    public void CountTheRepositoriesRead()
    {
        TableTitle title = new("worktree", Shown: 3, Total: 3, Filter: string.Empty, Selected: "Northwind.Orders-fix-123");

        Wording.WaitingText(ScanCount.None).ShouldBe("Scanning worktrees");
        Wording.WaitingText(new ScanCount(0, 55)).ShouldBe("Scanning worktrees: 0 of 55 repositories");
        Wording.Describe(title with { Scanning = new ScanCount(23, 55) }).ShouldBe("3 worktrees, selected: Northwind.Orders-fix-123, scanning 23 of 55 repositories");
        Wording.Describe(title with { Filter = "fix", Scanning = new ScanCount(2, 55) }).ShouldBe("3 of 3 worktrees match \"fix\", selected: Northwind.Orders-fix-123, scanning 2 of 55 repositories");
        Wording.Describe(title).ShouldBe("3 worktrees, selected: Northwind.Orders-fix-123");
    }

    [Fact]
    public void DescribeAFilterThatMatchesNothingOrTheOnlyRow()
    {
        Wording.Describe(new TableTitle("worktree", Shown: 0, Total: 12, Filter: "zzz", Selected: null)).ShouldBe("0 of 12 worktrees match \"zzz\"");
        Wording.Describe(new TableTitle("session", Shown: 1, Total: 1, Filter: "fix", Selected: "fix-123")).ShouldBe("1 of 1 session matches \"fix\", selected: fix-123");
    }

    [Fact]
    public void CountSessionsByStateNeedsInputFirst()
    {
        SessionRow[] rows =
        [
            SessionIn(DisplayState.Working, 0), SessionIn(DisplayState.NeedsInput, 1), SessionIn(DisplayState.Idle, 2),
            SessionIn(DisplayState.Completed, 3), SessionIn(DisplayState.NeedsInput, 4), SessionIn(DisplayState.Stopped, 5),
        ];

        Wording.SessionCounts(rows, AutomatedRuns.None).ShouldBe(
        [
            new TextPart("◐ 2 need input", TextTone.Amber), new TextPart("● 1 working", TextTone.Cyan), new TextPart("○ 1 idle", TextTone.Plain),
            new TextPart("✓ 1 completed", TextTone.Green), new TextPart("■ 1 stopped", TextTone.Grey),
        ]);
        Wording.SessionCounts([SessionIn(DisplayState.NeedsInput, 0)], AutomatedRuns.None).ShouldBe([new TextPart("◐ 1 needs input", TextTone.Amber)]);
        Wording.SessionCounts([], AutomatedRuns.None).ShouldBeEmpty();
    }

    [Fact]
    public void CountAStartingSessionWithTheWorkingOnes()
    {
        SessionRow[] rows = [SessionIn(new DisplayState.Starting(), 0), SessionIn(DisplayState.Working, 1)];

        Wording.SessionCounts(rows, AutomatedRuns.None).ShouldBe([new TextPart("● 2 working", TextTone.Cyan)]);
    }

    [Fact]
    public void EndTheCountsWithTheAutomatedRunsAndTheirMemoryInGrey()
    {
        SessionRow[] rows = [SessionIn(DisplayState.Working, 0), SessionIn(DisplayState.Stopped, 1)];

        Wording.SessionCounts(rows, new AutomatedRuns(1, MemorySize.FromMegabytes(216))).ShouldBe(
        [
            new TextPart("● 1 working", TextTone.Cyan), new TextPart("■ 1 stopped", TextTone.Grey), new TextPart("◇ 1 automated 216 MB", TextTone.Grey),
        ]);
        Wording.SessionCounts(rows, new AutomatedRuns(2, MemorySize.FromMegabytes(431)))[^1].ShouldBe(new TextPart("◇ 2 automated 431 MB", TextTone.Grey));
        Wording.SessionCounts([], new AutomatedRuns(1, MemorySize.FromMegabytes(216))).ShouldBe([new TextPart("◇ 1 automated 216 MB", TextTone.Grey)]);
    }

    [Fact]
    public void CountWorktreesByHealthThenTheWorkAtRisk()
    {
        WorktreeRow[] rows =
        [
            .. Enumerable.Range(0, 5).Select(index => WorktreeIn(WorktreeHealthKind.Ok, index, dirty: index < 2 ? 3 : 0, unpushed: index is 1 or 2 ? 4 : 0)),
            WorktreeIn(WorktreeHealthKind.Locked, 5), WorktreeIn(WorktreeHealthKind.Broken, 6),
        ];

        Wording.WorktreeCounts(rows).ShouldBe(
        [
            new TextPart("5 ok", TextTone.Plain), new TextPart("1 locked", TextTone.Amber), new TextPart("1 broken", TextTone.Red),
            new TextPart("2 with changes", TextTone.Amber), new TextPart("2 with unpushed commits", TextTone.Amber),
        ]);
        Wording.WorktreeCounts([WorktreeIn(WorktreeHealthKind.Ok, 0)]).ShouldBe([new TextPart("1 ok", TextTone.Plain)]);
    }

    [Fact]
    public void IgnoreAFilterOfOnlySpaces()
    {
        Wording.Describe(new TableTitle("session", Shown: 3, Total: 3, Filter: "  ", Selected: null)).ShouldBe("3 sessions");
    }

    [Fact]
    public void WordEveryDisplayState()
    {
        Wording.StateWord(DisplayState.Working).ShouldBe("working");
        Wording.StateWord(DisplayState.NeedsInput).ShouldBe("needs input");
        Wording.StateWord(DisplayState.Idle).ShouldBe("idle");
        Wording.StateWord(DisplayState.Completed).ShouldBe("completed");
        Wording.StateWord(DisplayState.Failed).ShouldBe("failed");
        Wording.StateWord(DisplayState.Stopped).ShouldBe("stopped");
        Wording.StateWord(new DisplayState.Starting()).ShouldBe("starting");
        Wording.StateWord(new DisplayState.Unknown("paused/dreaming")).ShouldBe("paused/dreaming");
    }

    [Fact]
    public void SayWhatEachTabWaitsFor()
    {
        Wording.WaitingText(ConsoleTab.Sessions).ShouldBe("Listing sessions");
        Wording.WaitingText(ConsoleTab.Worktrees).ShouldBe("Scanning worktrees");
        Wording.WaitingText(ConsoleTab.Config).ShouldBe("Reading the settings");
    }

    [Fact]
    public void SayHowEachTabsLoadFails()
    {
        Wording.LoadFailurePrefix(ConsoleTab.Sessions).ShouldBe("listing failed");
        Wording.LoadFailurePrefix(ConsoleTab.Worktrees).ShouldBe("scan failed");
        Wording.LoadFailurePrefix(ConsoleTab.Config).ShouldBe("reading failed");
    }

    [Fact]
    public void PutTheFilterBeingTypedBeforeTheTitle()
    {
        TableTitle title = new("session", Shown: 2, Total: 7, Filter: "tem", Selected: null);

        Wording.FilterBeingTyped("tem", title).ShouldBe($"filter: tem_  {Wording.Describe(title)}");
    }

    [Fact]
    public void MarkAGoneFolderBeforeItsLabel()
    {
        Wording.FolderGone(@"~\source\worktrees\Northwind.Orders-fix-123").ShouldBe(@"folder gone: ~\source\worktrees\Northwind.Orders-fix-123");
    }

    [Fact]
    public void SayInTheNameHelpWhatTheHeadingNames()
    {
        Wording.NameColumn.Meaning.ShouldBe("the session name given at launch, or the folder name for an unnamed one, under a heading\nnaming its repository, or the folder's label outside a repository, after folder gone:\nwhen the folder no longer exists");
        Wording.NameColumn.Meaning.Split('\n').ShouldAllBe(line => line.Length <= 90);
    }

    [Fact]
    public void SayInTheWorktreeHelpThatTheHeadingNamesTheRepository()
    {
        Wording.WorktreeColumn.Meaning.ShouldBe("the folder's slug, or its label when not named after its repository, or a branch row's branch,\nunder a heading naming the repository");
        Wording.WorktreeColumn.Meaning.ShouldNotContain("›");
    }

    [Fact]
    public void TipOnlyARowWhoseFolderHasGone()
    {
        SessionLocation gone = new SessionLocation.FolderGone("Northwind.Orders-fix-123");
        SessionRow background = SessionIn(DisplayState.Stopped, 1) with { Location = gone };
        Session.Interactive terminal = new(SessionId.From("sess-2"), Listed.As("repos-93"), FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-123"), DateTimeOffset.UnixEpoch, DisplayState.Idle, ProcessId: 4242);
        SessionRow interactive = background with { Session = terminal };

        Wording.SessionRowTip(background).ShouldBe("This session's folder no longer exists; d deletes the session.");
        Wording.SessionRowTip(background).Length.ShouldBeLessThanOrEqualTo(80);
        Wording.SessionRowTip(interactive).ShouldBe("This session's folder no longer exists.");
        Wording.SessionRowTip(SessionIn(DisplayState.Stopped, 1)).ShouldBeEmpty();
        Wording.SessionRowTip(SessionIn(DisplayState.Idle, 1) with { Location = new SessionLocation.Outside("notes") }).ShouldBeEmpty();
    }

    [Fact]
    public void HoldTheTabBlockAndTheGreyDotBetweenCounts()
    {
        Wording.TabBlock.ShouldBe("██");
        Wording.Dot.ShouldBe(new TextPart(" · ", TextTone.Grey));
    }

    private static string Text(IReadOnlyList<TextPart> row) => string.Concat(row.Select(part => part.Text));

    private static Settings Roots(params string[] roots) => Settings.Resolve([.. roots.Select(root => FolderPath.From(root))], new WorktreeRootChoice.BesideFirstRoot(), EditorChoice.VsCode, WorktreeBase.RemoteDefault, FolderPath.From(@"C:\Users\me"), checkForUpdates: Settings.ChecksForUpdatesWhenUnset, defaultPlace: Settings.PlaceWhenUnset, diagnosticLog: Settings.DiagnosticLogWhenUnset, beforeBranching: Settings.BeforeBranchingWhenUnset, sessionsRefresh: RefreshTimes.Sessions, worktreesRefresh: RefreshTimes.Worktrees);

    private static WorktreeRow WorktreeIn(WorktreeHealthKind health, int index, int dirty = 0, int unpushed = 0)
    {
        return new WorktreeRow(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders"), FolderPath.From($@"C:\Users\me\source\worktrees\Northwind.Orders-fix-{index}"), new Head.OnBranch(BranchName.From($"fix-{index}")), new WorktreeHealth(health, new HealthReason.None()), dirty, unpushed, new LastCommit.Unknown(), new WorktreeSession.None(), 0, OwnerExists: true, FolderExists: true);
    }

    private static SessionRow SessionIn(DisplayState state, int index)
    {
        Session.Background session = new(SessionId.From($"sess-{index}"), JobId.From($"81cdb0f{index}"), Listed.As($"fix-{index}"), FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders"), DateTimeOffset.UnixEpoch, state, new JobProcess.None());

        return new SessionRow(session, new SessionLocation.InRepository("Northwind.Orders", session.WorkingDirectory), new Head.OnBranch(BranchName.From("main")), new LiveTab.None(), HasTranscript: true);
    }
}