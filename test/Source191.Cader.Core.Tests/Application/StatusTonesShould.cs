using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>
/// The tone each status line message starts with: its glyph and colour, and the tone chosen for every status message and
/// outcome case. A new case needs a line in the tables here.
/// </summary>
public sealed class StatusTonesShould
{
    private static readonly BranchToConfirm Branch = new(FolderPath.From(@"C:\repos\Northwind.Orders"), BranchName.From("fix-123"));

    public static TheoryData<StatusTone, string, TextTone, TextTone> Tones => new()
    {
        { StatusTone.Success, "✓", TextTone.Green, TextTone.Green },
        { StatusTone.Notice, "!", TextTone.Orange, TextTone.Orange },
        { StatusTone.Failure, "✗", TextTone.Red, TextTone.Red },
        { StatusTone.Working, string.Empty, TextTone.Cyan, TextTone.Cyan },
        { StatusTone.Hint, string.Empty, TextTone.Plain, TextTone.Plain },
    };

    [Theory]
    [MemberData(nameof(Tones))]
    public void MarkEachToneWithItsGlyph(StatusTone tone, string glyph, TextTone markTone, TextTone wordsTone)
    {
        Wording.StatusMark(tone).ShouldBe(new TextPart(glyph, markTone));
        Wording.StatusWordsTone(tone).ShouldBe(wordsTone);
    }

    [Fact]
    public void OfferAMarkToCloseAMessage()
    {
        Wording.StatusClose.ShouldBe("✕");
        Wording.StatusCloseTip.ShouldBe("Close this message");
    }
    // Outcomes, each built with the placeholders below (every bool true, so a removal's FolderLeft is set); an outcome whose
    // tone depends on its data has its own facts too.

    private static readonly Dictionary<Type, StatusTone> OutcomeTones = new()
    {
        [typeof(StopSessionOutcome.Stopped)] = StatusTone.Success,
        [typeof(StopSessionOutcome.NotStopped)] = StatusTone.Failure,
        [typeof(AdoptSessionOutcome.NoMessages)] = StatusTone.Notice,
        [typeof(AdoptSessionOutcome.Moved)] = StatusTone.Success,
        [typeof(AdoptSessionOutcome.Failed)] = StatusTone.Failure,
        [typeof(AdoptSessionOutcome.ProcessGone)] = StatusTone.Notice,
        [typeof(RenameSessionOutcome.NoMessages)] = StatusTone.Notice,
        [typeof(RenameSessionOutcome.Renamed)] = StatusTone.Success,
        [typeof(RenameSessionOutcome.RenamedWithoutItsTab)] = StatusTone.Notice,
        [typeof(RenameSessionOutcome.Restored)] = StatusTone.Failure,
        [typeof(RenameSessionOutcome.Unsupervised)] = StatusTone.Failure,
        [typeof(RenameSessionOutcome.NotRemoved)] = StatusTone.Failure,
        [typeof(CloseEmptyTerminalsOutcome)] = StatusTone.Notice,
        [typeof(ResumeSessionsOutcome)] = StatusTone.Success,
        [typeof(DeleteSessionOutcome.Deleted)] = StatusTone.Success,
        [typeof(DeleteSessionOutcome.KeptWorktree)] = StatusTone.Notice,
        [typeof(DeleteSessionOutcome.RemovedWorktreeAndBranch)] = StatusTone.Notice,
        [typeof(DeleteSessionOutcome.BranchNotMerged)] = StatusTone.Notice,
        [typeof(DeleteSessionOutcome.RemovedWorktree)] = StatusTone.Success,
        [typeof(DeleteSessionOutcome.WorktreeInUse)] = StatusTone.Notice,
        [typeof(DeleteSessionOutcome.NotDeleted)] = StatusTone.Failure,
        [typeof(DeleteBranchOutcome)] = StatusTone.Success,
        [typeof(TidyUpOutcome)] = StatusTone.Success,
        [typeof(RemoveWorktreeOutcome.Refused)] = StatusTone.Notice,
        [typeof(RemoveWorktreeOutcome.Removed)] = StatusTone.Notice,
        [typeof(RemoveWorktreeOutcome.RemovedAndDeletedBranch)] = StatusTone.Notice,
        [typeof(RemoveWorktreeOutcome.BranchKept)] = StatusTone.Notice,
        [typeof(RemoveWorktreeOutcome.RemovedBranchNotDeleted)] = StatusTone.Notice,
        [typeof(RemoveWorktreeOutcome.DeletedFolder)] = StatusTone.Success,
        [typeof(RemoveWorktreeOutcome.DeletedFolderAndPruned)] = StatusTone.Success,
        [typeof(RemoveWorktreeOutcome.InUse)] = StatusTone.Notice,
        [typeof(PruneRepositoryOutcome)] = StatusTone.Success,
        [typeof(OpenShellOutcome)] = StatusTone.Success,
        [typeof(OpenTrustTabOutcome)] = StatusTone.Success,
        [typeof(FolderPathCopied)] = StatusTone.Success,
        [typeof(ClipboardBusy)] = StatusTone.Notice,
        [typeof(OpenSolutionOutcome.Opened)] = StatusTone.Success,
        [typeof(OpenSolutionOutcome.NoApplication)] = StatusTone.Failure,
        [typeof(OpenPullRequestOutcome)] = StatusTone.Success,
        [typeof(OpenInEditorOutcome.Opened)] = StatusTone.Success,
        [typeof(OpenInEditorOutcome.EditorNotFound)] = StatusTone.Failure,
        [typeof(OpenInEditorOutcome.EditorNotStarted)] = StatusTone.Failure,
        [typeof(OpenInEditorOutcome.FolderMissing)] = StatusTone.Notice,
        [typeof(OpenInEditorOutcome.FileMissing)] = StatusTone.Notice,
        [typeof(OpenTabOutcome.Opened)] = StatusTone.Notice,
        [typeof(OpenTabOutcome.SwitchedTo)] = StatusTone.Success,
        [typeof(OpenTabOutcome.NotFound)] = StatusTone.Notice,
        [typeof(StartSessionOutcome.StartedAndOpened)] = StatusTone.Success,
        [typeof(StartSessionOutcome.NotTrusted)] = StatusTone.Failure,
        [typeof(StartSessionOutcome.StartedWithoutATab)] = StatusTone.Notice,
        [typeof(StartSessionOutcome.Failed)] = StatusTone.Failure,
        [typeof(SaveSettingsOutcome)] = StatusTone.Success,
        [typeof(DescribeSessionOutcome.Described)] = StatusTone.Success,
        [typeof(DescribeSessionOutcome.Removed)] = StatusTone.Success,
        [typeof(ResetSettingsOutcome)] = StatusTone.Success,
        [typeof(RenameAccountOutcome.Renamed)] = StatusTone.Success,
        [typeof(RenameAccountOutcome.Unchanged)] = StatusTone.Hint,
        [typeof(ToggleUpdateCheckOutcome)] = StatusTone.Success,
        [typeof(ToggleDiagnosticLogOutcome)] = StatusTone.Success,
        [typeof(ToggleTabProfileOutcome)] = StatusTone.Success,
        [typeof(ClearDiagnosticLogOutcome.Cleared)] = StatusTone.Success,
        [typeof(ClearDiagnosticLogOutcome.NothingToClear)] = StatusTone.Hint,
        [typeof(ClearDiagnosticLogOutcome.PartlyCleared)] = StatusTone.Notice,
        [typeof(ClearDiagnosticLogOutcome.NoneCleared)] = StatusTone.Notice,
        [typeof(ProblemReportOutcome.Opened)] = StatusTone.Success,
        [typeof(ProblemReportOutcome.NotOpened)] = StatusTone.Failure,
        [typeof(ProblemReportOutcome.Copied)] = StatusTone.Success,
        [typeof(UpdateStartedOutcome)] = StatusTone.Success,
        [typeof(WingetMissingOutcome)] = StatusTone.Failure,
        [typeof(UpdateByHandOutcome.Opened)] = StatusTone.Notice,
        [typeof(UpdateByHandOutcome.NotOpened)] = StatusTone.Failure,
        [typeof(UpdateByHandOutcome.LocalBuild)] = StatusTone.Notice,
    };

    public static TheoryData<Type> OutcomeCases =>
        [.. typeof(Outcome).Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsAssignableTo(typeof(Outcome)))];

    public static TheoryData<Type, StatusTone> OutcomeTable => [.. OutcomeTones.Select(entry => (entry.Key, entry.Value))];

    [Theory]
    [MemberData(nameof(OutcomeCases))]
    public void ChooseAToneForEveryOutcomeCase(Type type)
    {
        OutcomeTones.ShouldContainKey(type, $"{type.Name} has no tone in this test's table: choose one, and an arm in Wording.ToneOf");
    }

    [Theory]
    [MemberData(nameof(OutcomeTable))]
    public void GiveEachOutcomeItsTone(Type type, StatusTone tone)
    {
        Wording.ToneOf((Outcome)Fixtures.Build(type)).ShouldBe(tone);
    }

    [Fact]
    public void MarkATabOpenedInAColourOfItsOwnAsDone()
    {
        Wording.ToneOf(new OpenTabOutcome.Opened(Listed.As("fix-123"), "Purple", ColourReused: false)).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new OpenTabOutcome.Opened(Listed.As("fix-123"), "Purple", ColourReused: true)).ShouldBe(StatusTone.Notice);
    }

    [Fact]
    public void MarkAStartByWhatHappenedToItsTab()
    {
        Wording.ToneOf(new StartSessionOutcome.StartedAndOpened("fix-123", JobId.From("81cdb0f9"), new OpenTabOutcome.Opened(Listed.As("fix-123"), "Purple", ColourReused: false), new BaseUpdate.Current())).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new StartSessionOutcome.StartedAndOpened("fix-123", JobId.From("81cdb0f9"), new OpenTabOutcome.Opened(Listed.As("fix-123"), "Purple", ColourReused: true), new BaseUpdate.Current())).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new StartSessionOutcome.StartedAndOpened("fix-123", JobId.From("81cdb0f9"), new OpenTabOutcome.NotFound(Listed.As("fix-123")), new BaseUpdate.Current())).ShouldBe(StatusTone.Notice);
    }

    public static TheoryData<BaseUpdate> UpdatesNotMade =>
    [
        new BaseUpdate.NotFetched(RemoteBranch.From("origin/main"), "fatal: Could not resolve host: github.com"),
        new BaseUpdate.NotFastForwarded(BranchName.From("main"), new FastForwardRefusal.CheckedOutElsewhere(FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Orders-main"))),
        new BaseUpdate.NotFastForwarded(BranchName.From("main"), new FastForwardRefusal.Refused("fatal: Not possible to fast-forward, aborting.")),
    ];

    [Theory]
    [MemberData(nameof(UpdatesNotMade))]
    public void MarkAStartWhoseBaseWasNotUpdatedAsANotice(BaseUpdate update)
    {
        Wording.ToneOf(new StartSessionOutcome.StartedAndOpened("fix-123", JobId.From("81cdb0f9"), new OpenTabOutcome.Opened(Listed.As("fix-123"), "Purple", ColourReused: false), update)).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new StartSessionOutcome.StartedAndOpened("fix-123", JobId.From("81cdb0f9"), new OpenTabOutcome.SwitchedTo(Listed.As("fix-123")), update)).ShouldBe(StatusTone.Notice);
    }

    [Fact]
    public void MarkAFailedStartAsAFailure()
    {
        Wording.ToneOf(new StartSessionOutcome.Failed("supervisor not running")).ShouldBe(StatusTone.Failure);
    }

    [Fact]
    public void MarkADeleteOrARemovalByWhatHappenedToTheWorktree()
    {
        Wording.ToneOf(new DeleteSessionOutcome.RemovedWorktree(Listed.As("fix-123"), new RemoveWorktreeOutcome.DeletedFolder("Northwind.Orders-fix-123"), TabClosed: false)).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new DeleteSessionOutcome.RemovedWorktree(Listed.As("fix-123"), new RemoveWorktreeOutcome.InUse("Northwind.Orders-fix-123"), TabClosed: false)).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new DeleteSessionOutcome.KeptWorktree(Listed.As("fix-123"), new RemovalReason.LeftoverFilesWouldBeLost(12, AtLeast: false), TabClosed: false)).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new DeleteSessionOutcome.RemovedWorktree(Listed.As("fix-123"), new RemoveWorktreeOutcome.Refused(new RemovalReason.OutsideTheRoots(FolderPath.From(@"D:\Northwind.Archive"))), TabClosed: false)).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new RemoveWorktreeOutcome.Refused(new RemovalReason.OutsideTheRoots(FolderPath.From(@"D:\Northwind.Archive")))).ShouldBe(StatusTone.Notice);
    }

    [Fact]
    public void MarkARemovalAsDoneWhenItsFolderWent()
    {
        Wording.ToneOf(new RemoveWorktreeOutcome.Removed("Northwind.Orders-fix-123", FolderLeft: false)).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new RemoveWorktreeOutcome.RemovedAndDeletedBranch("Northwind.Orders-fix-123", BranchName.From("fix-123"), FolderLeft: false)).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", Branch, CreatedHere: false, FolderLeft: false)).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: true, FolderLeft: false)).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new DeleteSessionOutcome.BranchNotMerged(Listed.As("fix-123"), Branch, TabClosed: true, FolderLeft: false)).ShouldBe(StatusTone.Success);
    }

    [Fact]
    public void MarkARemovalWhoseBranchWasKeptAsANotice()
    {
        Wording.ToneOf(new RemoveWorktreeOutcome.RemovedBranchNotDeleted("Northwind.Orders-fix-123", BranchName.From("fix-123"), "error: cannot lock ref", FolderLeft: false)).ShouldBe(StatusTone.Notice);
    }

    [Fact]
    public void MarkARemovalWhoseFolderWasLeftAsANotice()
    {
        Wording.ToneOf(new RemoveWorktreeOutcome.Removed("Northwind.Orders-fix-123", FolderLeft: true)).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new RemoveWorktreeOutcome.RemovedAndDeletedBranch("Northwind.Orders-fix-123", BranchName.From("fix-123"), FolderLeft: true)).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", Branch, CreatedHere: true, FolderLeft: true)).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: false, FolderLeft: true)).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new DeleteSessionOutcome.BranchNotMerged(Listed.As("fix-123"), Branch, TabClosed: false, FolderLeft: true)).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new DeleteSessionOutcome.RemovedWorktree(Listed.As("fix-123"), new RemoveWorktreeOutcome.Removed("Northwind.Orders-fix-123", FolderLeft: true), TabClosed: false)).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new StatusMessage.BranchKept(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", Branch, CreatedHere: false, FolderLeft: true))).ShouldBe(StatusTone.Notice);
    }

    [Fact]
    public void MarkClosingEmptyTabsAsDoneOnlyWhenNothingWasLeft()
    {
        Wording.ToneOf(new CloseEmptyTerminalsOutcome([Listed.As("fix-123")], [], [], [])).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new CloseEmptyTerminalsOutcome([], [Listed.As("fix-123")], [], [])).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new CloseEmptyTerminalsOutcome([Listed.As("fix-123")], [], [new SkippedSession(Listed.As("templates-sync"))], [])).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new CloseEmptyTerminalsOutcome([Listed.As("fix-123")], [], [], [Listed.As("templates-sync")])).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new CloseEmptyTerminalsOutcome([], [], [], [])).ShouldBe(StatusTone.Notice);
    }

    [Fact]
    public void MarkAResumeAsDoneOnlyWhenEveryChosenSessionResumed()
    {
        Wording.ToneOf(new ResumeSessionsOutcome(2, 2, [])).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new ResumeSessionsOutcome(1, 2, [])).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new ResumeSessionsOutcome(2, 2, [new ResumeNote.NeverSentAMessage(Listed.As("fix-123"))])).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new ResumeSessionsOutcome(1, 2, [new ResumeNote.NotRemoved(Listed.As("fix-123"), "Session 81cdb0f9 not found")])).ShouldBe(StatusTone.Notice);
    }

    [Fact]
    public void MarkATidyUpAsDoneOnlyWhenItKeptNothing()
    {
        Wording.ToneOf(new TidyUpOutcome(new TidyCounts(2, 0, 0, 0), [])).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new TidyUpOutcome(new TidyCounts(1, 0, 0, 0), [new KeptLine("spike-refunds", new KeptBecause.Failed())])).ShouldBe(StatusTone.Notice);
    }

    // Status messages, each built with the placeholders below; the placeholder outcome is a success.

    private static readonly Dictionary<Type, StatusTone> StatusMessageTones = new()
    {
        [typeof(StatusMessage.Blank)] = StatusTone.Hint,
        [typeof(StatusMessage.NoSessionSelected)] = StatusTone.Notice,
        [typeof(StatusMessage.RunsInOwnTerminal)] = StatusTone.Notice,
        [typeof(StatusMessage.NeverSentAMessage)] = StatusTone.Notice,
        [typeof(StatusMessage.FolderGone)] = StatusTone.Notice,
        [typeof(StatusMessage.NoEmptyTerminals)] = StatusTone.Notice,
        [typeof(StatusMessage.NoMessagesToRename)] = StatusTone.Notice,
        [typeof(StatusMessage.WorkingSoRenameWaits)] = StatusTone.Notice,
        [typeof(StatusMessage.RenameCancelled)] = StatusTone.Hint,
        [typeof(StatusMessage.InvalidName)] = StatusTone.Notice,
        [typeof(StatusMessage.InvalidDescription)] = StatusTone.Notice,
        [typeof(StatusMessage.CannotBeDescribed)] = StatusTone.Notice,
        [typeof(StatusMessage.InvalidAccountLabel)] = StatusTone.Notice,
        [typeof(StatusMessage.AlreadyInBackground)] = StatusTone.Notice,
        [typeof(StatusMessage.WorkingSoAdoptWaits)] = StatusTone.Notice,
        [typeof(StatusMessage.NoWorktreeSelected)] = StatusTone.Notice,
        [typeof(StatusMessage.NotRemoved)] = StatusTone.Notice,
        [typeof(StatusMessage.ForceCancelled)] = StatusTone.Hint,
        [typeof(StatusMessage.NothingTyped)] = StatusTone.Notice,
        [typeof(StatusMessage.TypedWrongName)] = StatusTone.Notice,
        [typeof(StatusMessage.NothingToPrune)] = StatusTone.Notice,
        [typeof(StatusMessage.LeftoverFolder)] = StatusTone.Notice,
        [typeof(StatusMessage.NoSessionIn)] = StatusTone.Notice,
        [typeof(StatusMessage.NoWorktree)] = StatusTone.Notice,
        [typeof(StatusMessage.NotDeletedOnOrigin)] = StatusTone.Notice,
        [typeof(StatusMessage.SessionNotListed)] = StatusTone.Notice,
        [typeof(StatusMessage.NoPullRequest)] = StatusTone.Notice,
        [typeof(StatusMessage.NothingToMeasure)] = StatusTone.Notice,
        [typeof(StatusMessage.NoSolution)] = StatusTone.Notice,
        [typeof(StatusMessage.WizardTooSmall)] = StatusTone.Notice,
        [typeof(StatusMessage.Kept)] = StatusTone.Hint,
        [typeof(StatusMessage.NothingToResume)] = StatusTone.Hint,
        [typeof(StatusMessage.NotScannedYet)] = StatusTone.Notice,
        [typeof(StatusMessage.NothingToTidy)] = StatusTone.Hint,
        [typeof(StatusMessage.NothingTicked)] = StatusTone.Hint,
        [typeof(StatusMessage.NoSessionNeedsInput)] = StatusTone.Hint,
        [typeof(StatusMessage.UpToDate)] = StatusTone.Success,
        [typeof(StatusMessage.ReleasesNotReached)] = StatusTone.Notice,
        [typeof(StatusMessage.NewerReleaseFound)] = StatusTone.Notice,
        [typeof(StatusMessage.UpdatedTo)] = StatusTone.Hint,
        [typeof(StatusMessage.UpdateCheckOff)] = StatusTone.Notice,
        [typeof(StatusMessage.LocalBuild)] = StatusTone.Notice,
        [typeof(StatusMessage.NoDialogFor)] = StatusTone.Failure,
        [typeof(StatusMessage.Working)] = StatusTone.Working,
        [typeof(StatusMessage.StillRunning)] = StatusTone.Notice,
        [typeof(StatusMessage.Launching)] = StatusTone.Working,
        [typeof(StatusMessage.Reported)] = StatusTone.Success,
        [typeof(StatusMessage.BranchKept)] = StatusTone.Success,
        [typeof(StatusMessage.Followed)] = StatusTone.Success,
        [typeof(StatusMessage.Failed)] = StatusTone.Failure,
        [typeof(StatusMessage.SetupAdvice)] = StatusTone.Hint,
        [typeof(StatusMessage.NoPathHere)] = StatusTone.Notice,
        [typeof(StatusMessage.NoSettingSelected)] = StatusTone.Notice,
        [typeof(StatusMessage.NoLogToClear)] = StatusTone.Hint,
        [typeof(StatusMessage.LogFilesNotRead)] = StatusTone.Hint,
        [typeof(StatusMessage.ClearsOnlyTheLog)] = StatusTone.Hint,
        [typeof(StatusMessage.ResetsOnlySettings)] = StatusTone.Hint,
        [typeof(StatusMessage.AlreadyDefault)] = StatusTone.Hint,
    };

    public static TheoryData<Type> StatusMessageCases => [.. typeof(StatusMessage).GetNestedTypes().Where(type => type.IsAssignableTo(typeof(StatusMessage)))];

    public static TheoryData<Type, StatusTone> StatusMessageTable => [.. StatusMessageTones.Select(entry => (entry.Key, entry.Value))];

    [Theory]
    [MemberData(nameof(StatusMessageCases))]
    public void ChooseAToneForEveryStatusMessageCase(Type type)
    {
        StatusMessageTones.ShouldContainKey(type, $"{type.Name} has no tone in this test's table: choose one, and an arm in Wording.ToneOf");
    }

    [Theory]
    [MemberData(nameof(StatusMessageTable))]
    public void GiveEachStatusMessageItsTone(Type type, StatusTone tone)
    {
        Wording.ToneOf((StatusMessage)Fixtures.Build(type)).ShouldBe(tone);
    }

    [Fact]
    public void MarkAReportWithItsOutcomesTone()
    {
        Wording.ToneOf(new StatusMessage.Reported(new ClipboardBusy())).ShouldBe(StatusTone.Notice);
        Wording.ToneOf(new StatusMessage.Reported(new StartSessionOutcome.Failed("no claude"))).ShouldBe(StatusTone.Failure);
    }

    [Fact]
    public void MarkAKeptBranchWithItsRemovalsTone()
    {
        Wording.ToneOf(new StatusMessage.BranchKept(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", Branch, CreatedHere: true, FolderLeft: false))).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new StatusMessage.BranchKept(new DeleteSessionOutcome.WorktreeInUse(Listed.As("fix-123"), "Northwind.Orders-fix-123", TabClosed: false))).ShouldBe(StatusTone.Notice);
    }

    [Fact]
    public void MarkAResultAndWhatFollowedWithWhatFollowed()
    {
        Wording.ToneOf(new StatusMessage.Followed(new RemoveWorktreeOutcome.InUse("Northwind.Orders-fix-123"), new DeleteBranchOutcome())).ShouldBe(StatusTone.Success);
        Wording.ToneOf(new StatusMessage.Followed(new DeleteBranchOutcome(), new ClipboardBusy())).ShouldBe(StatusTone.Notice);
    }

    [Fact]
    public void MarkAFailedPullRequestLookUpAsAFailure()
    {
        Wording.ToneOf(new StatusMessage.NoPullRequest("fix-123", PullRequestGap.Failed, new LookupHost.Known(PullRequestHost.GitHub))).ShouldBe(StatusTone.Failure);
        Wording.ToneOf(new StatusMessage.NoPullRequest("fix-123", PullRequestGap.NoPullRequest, new LookupHost.Known(PullRequestHost.GitHub))).ShouldBe(StatusTone.Notice);
    }
}