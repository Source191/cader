using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>
/// Every sentence a handler or <c>cader here</c> reports, verbatim, with the outcome that produces it: one fact per
/// outcome case and per pluralisation. A new outcome case needs a fact here.
/// </summary>
public sealed class WordingOfOutcomesShould
{
    private static readonly BranchToConfirm Branch = new(FolderPath.From(@"C:\repos\Northwind.Orders"), BranchName.From("fix-123"));

    public static TheoryData<Type> OutcomeCases =>
        [.. typeof(Outcome).Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsAssignableTo(typeof(Outcome)))];

    [Theory]
    [MemberData(nameof(OutcomeCases))]
    public void HaveWordsForEveryOutcomeCase(Type type)
    {
        Outcome outcome = (Outcome)Fixtures.Build(type);

        Wording.Describe(outcome).ShouldNotBe(outcome.ToString(), $"{type.Name} has no arm in Wording.Describe");
    }

    /// <summary>The comma key opened the settings dialog until the Config tab replaced it; no outcome may still send the user there.</summary>
    [Theory]
    [MemberData(nameof(OutcomeCases))]
    public void NeverOfferTheCommaKey(Type type)
    {
        Outcome outcome = (Outcome)Fixtures.Build(type);

        string words = Wording.Describe(outcome);

        words.ShouldNotContain("press ,", Case.Insensitive);
        words.ShouldNotContain(" , ");
        words.ShouldNotContain("in settings", Case.Insensitive);
    }

    [Fact]
    public void SayTheUpdateStarted()
    {
        Wording.Describe(new UpdateStartedOutcome("0.10.0")).ShouldBe("Updating to 0.10.0 in a new tab; it starts again there when it is done.");
    }

    [Fact]
    public void SayWingetIsMissingAndWhereToGetTheRelease()
    {
        Wording.Describe(new WingetMissingOutcome(ReleaseVersions.Version("0.21.0"))).ShouldBe("winget was not found on the PATH, so Cader cannot install 0.21.0 itself; download it from https://github.com/Source191/cader/releases/tag/v0.21.0");
    }

    [Fact]
    public void SayTheReleasePageOpenedForACopyThatCannotUpdateItself()
    {
        Wording.Describe(new UpdateByHandOutcome.Opened("0.22.0")).ShouldBe("This copy of Cader cannot update itself: download 0.22.0 from the release page now open in the browser.");
    }

    [Fact]
    public void SayWhyTheReleasePageDidNotOpen()
    {
        Wording.Describe(new UpdateByHandOutcome.NotOpened("0.22.0", "PowerShell 7 (pwsh.exe) was not found on the PATH, so nothing can be opened."))
            .ShouldBe("The 0.22.0 release page did not open: PowerShell 7 (pwsh.exe) was not found on the PATH, so nothing can be opened.");
    }

    [Fact]
    public void SendALocalBuildBackToInstallLocal()
    {
        Wording.Describe(new UpdateByHandOutcome.LocalBuild()).ShouldBe(@"This is a local build: rerun tools\install-local.ps1 to update it.");
    }

    [Fact]
    public void SaySettingsSaved()
    {
        Wording.Describe(new SaveSettingsOutcome()).ShouldBe("Settings saved.");
    }

    [Fact]
    public void SayWhetherTheUpdateCheckIsOn()
    {
        Wording.Describe(new ToggleUpdateCheckOutcome(On: true)).ShouldBe("The update check is on: GitHub is asked once a day and when you press U.");
        Wording.Describe(new ToggleUpdateCheckOutcome(On: false)).ShouldBe("The update check is off.");
        Wording.Describe(new RenameAccountOutcome.Renamed(AccountLabel.From("1"), AccountLabel.From("work"))).ShouldBe("Account 1 is now work.");
        Wording.Describe(new RenameAccountOutcome.Unchanged(AccountLabel.From("work"))).ShouldBe("Account work keeps its label.");
    }

    [Fact]
    public void SayWhetherNewSessionTabsRunThePowerShellProfile()
    {
        Wording.Describe(new ToggleTabProfileOutcome(On: true)).ShouldBe("New session tabs now run your PowerShell profile first.");
        Wording.Describe(new ToggleTabProfileOutcome(On: false)).ShouldBe("New session tabs now start without your PowerShell profile.");
    }

    [Fact]
    public void SayWhereTheDiagnosticLogIsWrittenOrThatItIsOff()
    {
        Wording.Describe(new ToggleDiagnosticLogOutcome(On: true, File: @"C:\Users\me\AppData\Local\Cader\cader.log")).ShouldBe(@"The diagnostic log is on: it is now written to C:\Users\me\AppData\Local\Cader\cader.log.");
        Wording.Describe(new ToggleDiagnosticLogOutcome(On: false, File: @"C:\Users\me\AppData\Local\Cader\cader.log")).ShouldBe("The diagnostic log is off.");
    }

    [Fact]
    public void SayHowMuchOfTheLogWasDeletedAndThatTheReportKeepsItsEvents()
    {
        Wording.Describe(new ClearDiagnosticLogOutcome.Cleared(Files: 2, Bytes: 13_002_282)).ShouldBe("Deleted 2 log files (12.4 MB); the events kept for a problem report are unchanged.");
        Wording.Describe(new ClearDiagnosticLogOutcome.Cleared(Files: 1, Bytes: 300)).ShouldBe("Deleted 1 log file (1 KB); the events kept for a problem report are unchanged.");
    }

    [Fact]
    public void SayThereWasNoLogFileToDelete()
    {
        Wording.Describe(new ClearDiagnosticLogOutcome.NothingToClear()).ShouldBe("There is no log file to delete.");
    }

    [Fact]
    public void SayALogFileInUseWasKeptAndToTryAgain()
    {
        Wording.Describe(new ClearDiagnosticLogOutcome.PartlyCleared(Files: 1, Bytes: 512_000, Kept: 1))
            .ShouldBe("Deleted 1 log file (500 KB), but 1 could not be deleted: another program may have it open, so try again.");
    }

    [Fact]
    public void SayNoLogFileCouldBeDeletedWithoutSayingAnyWas()
    {
        Wording.Describe(new ClearDiagnosticLogOutcome.NoneCleared(Kept: 1)).ShouldBe("No log file could be deleted: another program may have it open, so try again.");
        Wording.Describe(new ClearDiagnosticLogOutcome.NoneCleared(Kept: 2)).ShouldBe("No log file could be deleted: another program may have them open, so try again.");
    }

    // Sessions.

    [Fact]
    public void SayASessionStopped()
    {
        Wording.Describe(new StopSessionOutcome.Stopped(Listed.As("fix-123"), TabClosed: false)).ShouldBe("Stopped fix-123.");
        Wording.Describe(new StopSessionOutcome.Stopped(Listed.As("fix-123"), TabClosed: true)).ShouldBe("Stopped fix-123 and closed its tab.");
    }

    [Fact]
    public void SayThereIsNothingToMoveWithoutMessages()
    {
        Wording.Describe(new AdoptSessionOutcome.NoMessages(Listed.As("repos-f6")))
            .ShouldBe("repos-f6 has no messages yet, so there is nothing to move. Send it something in its tab first, or close that tab and start a session here.");
    }

    [Fact]
    public void SayASessionMovedIntoTheBackground()
    {
        Wording.Describe(new AdoptSessionOutcome.Moved(Listed.As("repos-31"), TabClosed: false)).ShouldBe("Moved repos-31 into the background.");
        Wording.Describe(new AdoptSessionOutcome.Moved(Listed.As("repos-31"), TabClosed: true)).ShouldBe("Moved repos-31 into the background and closed its old tab.");
    }

    [Fact]
    public void SayWhyAMoveFailed()
    {
        Wording.Describe(new AdoptSessionOutcome.Failed(Listed.As("repos-31"), "it started a copy")).ShouldBe("Could not move repos-31 into the background: it started a copy");
    }

    [Fact]
    public void RefuseARenameWithoutMessages()
    {
        Wording.Describe(new RenameSessionOutcome.NoMessages(Listed.As("fix-123"))).ShouldBe("fix-123 has no messages yet, so it cannot be renamed; send it something first.");
    }

    [Fact]
    public void SayASessionWasRenamed()
    {
        Wording.Describe(new RenameSessionOutcome.Renamed(Listed.As("fix-123"), SessionName.From("fix-124"), TabMoved: false)).ShouldBe("Renamed fix-123 to fix-124; it restarts idle and keeps its conversation.");
        Wording.Describe(new RenameSessionOutcome.Renamed(Listed.As("fix-123"), SessionName.From("fix-124"), TabMoved: true)).ShouldBe("Renamed fix-123 to fix-124 and moved its tab; it restarts idle and keeps its conversation.");
    }

    [Fact]
    public void SayASessionWasRenamedButItsTabWasNotReopened()
    {
        Wording.Describe(new RenameSessionOutcome.RenamedWithoutItsTab(Listed.As("fix-123"), SessionName.From("fix-124")))
            .ShouldBe("Renamed fix-123 to fix-124; it restarts idle and keeps its conversation, but Windows Terminal would not reopen its tab: Enter opens a new one.");
    }

    [Fact]
    public void SayAFailedRenameWasPutBack()
    {
        Wording.Describe(new RenameSessionOutcome.Restored(Listed.As("fix-123"), "boom", TabClosed: false)).ShouldBe("Could not rename fix-123: boom; it is back under its old name.");
        Wording.Describe(new RenameSessionOutcome.Restored(Listed.As("fix-123"), "boom", TabClosed: true)).ShouldBe("Could not rename fix-123: boom; it is back under its old name and its tab is closed: Enter opens a new one.");
    }

    [Fact]
    public void SayHowToResumeAfterARenameAndItsRestoreBothFailed()
    {
        Wording.Describe(new RenameSessionOutcome.Unsupervised(Listed.As("fix-123"), "boom", SessionId.From("sess-1"), "bang"))
            .ShouldBe("Could not rename fix-123: boom; resume it with claude --bg --resume sess-1 (bang).");
    }

    [Fact]
    public void NameTheOneTabClosed()
    {
        Wording.Describe(new CloseEmptyTerminalsOutcome([Listed.As("repos-f6")], [], [], [])).ShouldBe("Closed 1 tab: repos-f6.");
    }

    [Fact]
    public void NameTheTabsClosed()
    {
        Wording.Describe(new CloseEmptyTerminalsOutcome([Listed.As("repos-f6"), Listed.As("repos-a1")], [], [], [])).ShouldBe("Closed 2 tabs: repos-f6, repos-a1.");
    }

    [Fact]
    public void NameTheOneSessionEndedWithoutATab()
    {
        Wording.Describe(new CloseEmptyTerminalsOutcome([], [Listed.As("repos-f6")], [], []))
            .ShouldBe("Ended 1 session: repos-f6 (not in a Windows Terminal tab, so nothing to close).");
    }

    [Fact]
    public void NameTheSessionsEndedWithoutATab()
    {
        Wording.Describe(new CloseEmptyTerminalsOutcome([], [Listed.As("repos-f6"), Listed.As("repos-a1")], [], []))
            .ShouldBe("Ended 2 sessions: repos-f6, repos-a1 (not in a Windows Terminal tab, so nothing to close).");
    }

    [Fact]
    public void SayThereWasNothingToClose()
    {
        Wording.Describe(new CloseEmptyTerminalsOutcome([], [], [], [])).ShouldBe("Nothing to close.");
    }

    [Fact]
    public void SayWhyNothingWasClosed()
    {
        Wording.Describe(new CloseEmptyTerminalsOutcome([], [], [new SkippedSession(Listed.As("repos-31"))], []))
            .ShouldBe("Nothing closed: repos-31 has messages (press b to move it into the background).");
    }

    [Fact]
    public void SayWhyNothingWasClosedForEverySessionSkippedOrGone()
    {
        Wording.Describe(new CloseEmptyTerminalsOutcome([], [], [new SkippedSession(Listed.As("repos-31"))], [Listed.As("repos-f6")]))
            .ShouldBe("Nothing closed: repos-31 has messages (press b to move it into the background); repos-f6 no longer runs under its listed process (refresh and try again).");
    }

    [Fact]
    public void NameWhatWasClosedEndedAndSkipped()
    {
        Wording.Describe(new CloseEmptyTerminalsOutcome([Listed.As("repos-f6")], [Listed.As("repos-a1")], [new SkippedSession(Listed.As("repos-93"))], []))
            .ShouldBe("Closed 1 tab: repos-f6. Ended 1 session: repos-a1 (not in a Windows Terminal tab, so nothing to close). Skipped: repos-93 has messages (press b to move it into the background).");
    }

    [Fact]
    public void SayWhyNothingWasClosedWhenAProcessIdWasReused()
    {
        Wording.Describe(new CloseEmptyTerminalsOutcome([], [], [], [Listed.As("repos-f6")]))
            .ShouldBe("Nothing closed: repos-f6 no longer runs under its listed process (refresh and try again).");
    }

    [Fact]
    public void NameASessionLeftAloneBesideTheOnesClosedAndSkipped()
    {
        Wording.Describe(new CloseEmptyTerminalsOutcome([Listed.As("repos-f6")], [], [new SkippedSession(Listed.As("repos-93"))], [Listed.As("repos-a1")]))
            .ShouldBe("Closed 1 tab: repos-f6. Skipped: repos-93 has messages (press b to move it into the background); repos-a1 no longer runs under its listed process (refresh and try again).");
    }

    [Fact]
    public void SayAMoveWasRefusedBecauseTheProcessIdWasReused()
    {
        Wording.Describe(new AdoptSessionOutcome.ProcessGone(Listed.As("repos-31"))).ShouldBe("Could not move repos-31: it no longer runs under its listed process. Refresh and try again.");
    }

    [Fact]
    public void CountTheSessionsResumed()
    {
        Wording.Describe(new ResumeSessionsOutcome(3, 3, [])).ShouldBe("Resumed 3 of 3, each in its own tab.");
    }

    [Fact]
    public void SayNoTabOpenedWhenNoSessionResumed()
    {
        Wording.Describe(new ResumeSessionsOutcome(0, 1, [new ResumeNote.NeverSentAMessage(Listed.As("repos-f6"))]))
            .ShouldBe("Resumed 0 of 1. Notes: repos-f6: never sent a message, so there is nothing to resume; d deletes it");
    }

    [Fact]
    public void AddANoteForEachSessionThatDidNotResume()
    {
        Wording.Describe(new ResumeSessionsOutcome(1, 3, [new ResumeNote.NeverSentAMessage(Listed.As("repos-f6")), new ResumeNote.Failed(Listed.As("fix-123"), "boom", SessionId.From("sess-1"))]))
            .ShouldBe("Resumed 1 of 3, each in its own tab. Notes: repos-f6: never sent a message, so there is nothing to resume; d deletes it; fix-123: boom; resume it with claude --bg --resume sess-1");
    }

    [Fact]
    public void GiveTheCommandThatBringsBackASessionWhoseResumeFailed()
    {
        Wording.Describe(new ResumeSessionsOutcome(0, 1, [new ResumeNote.Failed(Listed.As("fix-123"), "Workspace not trusted", SessionId.From("sess-1"))]))
            .ShouldBe("Resumed 0 of 1. Notes: fix-123: Workspace not trusted; resume it with claude --bg --resume sess-1");
    }

    [Fact]
    public void SayASessionWasDeleted()
    {
        Wording.Describe(new DeleteSessionOutcome.Deleted(Listed.As("fix-123"), TabClosed: false)).ShouldBe("Deleted fix-123.");
        Wording.Describe(new DeleteSessionOutcome.Deleted(Listed.As("fix-123"), TabClosed: true)).ShouldBe("Deleted fix-123 and closed its tab.");
        Wording.Describe(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: true, FolderLeft: false)).ShouldBe("Deleted fix-123 and closed its tab, and removed the worktree and branch fix-123.");
    }

    [Fact]
    public void SayWhyADeletedSessionsWorktreeWasKept()
    {
        Wording.Describe(new DeleteSessionOutcome.KeptWorktree(Listed.As("fix-123"), new RemovalReason.ChangesWouldBeLost(1), TabClosed: false))
            .ShouldBe("Deleted fix-123; kept its worktree because 1 changed or untracked files would be lost.");
    }

    [Fact]
    public void SayHowToDeleteAKeptWorktreeThatStillHoldsFiles()
    {
        Wording.Describe(new DeleteSessionOutcome.KeptWorktree(Listed.As("fix-123"), new RemovalReason.LeftoverFilesWouldBeLost(12, AtLeast: false), TabClosed: false))
            .ShouldBe("Deleted fix-123; kept its worktree because 12 files that git no longer tracks would be lost; force remove (D) on the Worktrees tab deletes it.");
    }

    [Fact]
    public void SayAKeptWorktreeWhoseRepositoryHasGone()
    {
        Wording.Describe(new DeleteSessionOutcome.KeptWorktree(Listed.As("fix-123"), new RemovalReason.RepositoryGone(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders")), TabClosed: false))
            .ShouldBe(@"Deleted fix-123; kept its worktree because its repository C:\Users\me\source\repos\Northwind.Orders no longer exists; remove it from the Worktrees tab.");
    }

    [Fact]
    public void SayAKeptWorktreeThatGitCouldNotInspect()
    {
        Wording.Describe(new DeleteSessionOutcome.KeptWorktree(Listed.As("fix-123"), new RemovalReason.GitFailed("fatal: not a git repository"), TabClosed: false))
            .ShouldBe("Deleted fix-123; kept its worktree because git could not inspect it: fatal: not a git repository; check it on the Worktrees tab.");
    }

    [Fact]
    public void SayALeftoverOutsideTheRootsWasNotRemoved()
    {
        Wording.Describe(new RemoveWorktreeOutcome.Refused(new RemovalReason.OutsideTheRoots(FolderPath.From(@"D:\Northwind.Archive"))))
            .ShouldBe(@"Not removed: D:\Northwind.Archive is outside the repository roots and the worktree root, so it is not deleted.");
    }

    [Fact]
    public void SayADeletedSessionsWorktreeAndBranchWentToo()
    {
        Wording.Describe(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: false, FolderLeft: false)).ShouldBe("Deleted fix-123 and removed the worktree and branch fix-123.");
    }

    [Fact]
    public void SayADeletedSessionsTabWasClosedBeforeItsBranchIsNotMerged()
    {
        Wording.Describe(new DeleteSessionOutcome.BranchNotMerged(Listed.As("fix-123"), Branch, TabClosed: true, FolderLeft: false)).ShouldBe("Deleted fix-123 and closed its tab, and removed the worktree; branch fix-123 is not merged.");
    }

    [Fact]
    public void SayADeletedSessionsBranchIsNotMerged()
    {
        Wording.Describe(new DeleteSessionOutcome.BranchNotMerged(Listed.As("fix-123"), Branch, TabClosed: false, FolderLeft: false)).ShouldBe("Deleted fix-123 and removed the worktree; branch fix-123 is not merged.");
    }

    [Fact]
    public void SayABranchWasDeleted()
    {
        Wording.Describe(new DeleteBranchOutcome()).ShouldBe("Branch deleted.");
    }

    // Worktrees.

    [Theory]
    [InlineData(1, 0, 0, 0, "Tidied up 1 worktree.")]
    [InlineData(2, 1, 0, 3, "Tidied up 2 worktrees, 1 branch and 3 sessions.")]
    [InlineData(1, 2, 1, 1, "Tidied up 1 worktree, 2 branches, 1 folder and 1 session.")]
    [InlineData(0, 0, 2, 0, "Tidied up 2 folders.")]
    public void CountWhatATidyUpRemovedLeavingOutNone(int worktrees, int branches, int folders, int sessions, string expected)
    {
        Wording.Describe(new TidyUpOutcome(new TidyCounts(worktrees, branches, folders, sessions), [])).ShouldBe(expected);
    }

    [Fact]
    public void NameEachLineATidyUpKeptWithItsReason()
    {
        TidyUpOutcome outcome = new(new TidyCounts(1, 0, 0, 0), [
            new KeptLine("Northwind.Orders-fix-123", new KeptBecause.Refused(new RemovalReason.LiveSession(Listed.As("fix-123")))),
            new KeptLine("Northwind.Orders-old", new KeptBecause.InUse()),
            new KeptLine("spike-refunds", new KeptBecause.Failed())]);

        Wording.Describe(outcome).ShouldBe("Tidied up 1 worktree. Kept Northwind.Orders-fix-123: session fix-123 is using it; Northwind.Orders-old: a tab or program is using its folder; spike-refunds: git or Claude Code could not remove it.");
    }

    [Fact]
    public void SayATidyUpThatKeptEveryLineTidiedNothing()
    {
        TidyUpOutcome outcome = new(TidyCounts.None, [new KeptLine("Northwind.Orders-old", new KeptBecause.Refused(new RemovalReason.LeftoverFilesWouldBeLost(1, AtLeast: false)))]);

        Wording.Describe(outcome).ShouldBe("Nothing was tidied up. Kept Northwind.Orders-old: 1 files that git no longer tracks would be lost.");
    }

    [Fact]
    public void GiveTheReasonARemovalWasRefused()
    {
        Wording.Describe(new RemoveWorktreeOutcome.Refused(new RemovalReason.ChangesWouldBeLost(3))).ShouldBe("Not removed: 3 changed or untracked files would be lost.");
    }

    [Fact]
    public void SayAWorktreeIsStillInUse()
    {
        Wording.Describe(new RemoveWorktreeOutcome.InUse("Northwind.Orders-fix-123")).ShouldBe("Not removed: the folder Northwind.Orders-fix-123 is still in use by a tab or program; close it and remove again.");
        Wording.Describe(new DeleteSessionOutcome.WorktreeInUse(Listed.As("fix-123"), "Northwind.Orders-fix-123", TabClosed: false))
            .ShouldBe("Deleted fix-123; its worktree folder Northwind.Orders-fix-123 is still in use by a tab or program: close it and remove the folder from the worktrees view.");
    }

    [Fact]
    public void SayTheFolderWasLeftAfterARemoval()
    {
        const string Left = " The worktree's folder was left because a tab or program still has it open; close that and remove it from the worktrees view.";

        Wording.Describe(new RemoveWorktreeOutcome.Removed("Northwind.Orders-fix-123", FolderLeft: true)).ShouldBe("Removed Northwind.Orders-fix-123." + Left);
        Wording.Describe(new RemoveWorktreeOutcome.RemovedAndDeletedBranch("Northwind.Orders-fix-123", BranchName.From("fix-123"), FolderLeft: true))
            .ShouldBe("Removed Northwind.Orders-fix-123 and deleted its merged branch fix-123." + Left);
        Wording.Describe(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", Branch, CreatedHere: false, FolderLeft: true))
            .ShouldBe("Removed Northwind.Orders-fix-123; branch fix-123 was not created here, so it is kept." + Left);
        Wording.Describe(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", Branch, CreatedHere: true, FolderLeft: true))
            .ShouldBe("Removed Northwind.Orders-fix-123; branch fix-123 is not merged." + Left);
        Wording.Describe(new DeleteSessionOutcome.RemovedWorktreeAndBranch(Listed.As("fix-123"), BranchName.From("fix-123"), TabClosed: false, FolderLeft: true))
            .ShouldBe("Deleted fix-123 and removed the worktree and branch fix-123." + Left);
        Wording.Describe(new DeleteSessionOutcome.BranchNotMerged(Listed.As("fix-123"), Branch, TabClosed: false, FolderLeft: true))
            .ShouldBe("Deleted fix-123 and removed the worktree; branch fix-123 is not merged." + Left);
        Wording.Describe(new DeleteSessionOutcome.RemovedWorktree(Listed.As("fix-123"), new RemoveWorktreeOutcome.Removed("Northwind.Orders-fix-123", FolderLeft: true), TabClosed: false))
            .ShouldBe("Deleted fix-123; removed Northwind.Orders-fix-123." + Left);
    }

    [Fact]
    public void SayABrokenWorktreeWasDeletedWithTheSession()
    {
        Wording.Describe(new DeleteSessionOutcome.RemovedWorktree(Listed.As("fix-123"), new RemoveWorktreeOutcome.DeletedFolderAndPruned("Northwind.Orders-fix-123", 1, "Northwind.Orders"), TabClosed: false))
            .ShouldBe("Deleted fix-123; deleted the folder Northwind.Orders-fix-123 and pruned 1 stale registration from Northwind.Orders.");
    }

    [Fact]
    public void SayAWorktreeWasRemoved()
    {
        Wording.Describe(new RemoveWorktreeOutcome.Removed("Northwind.Orders-fix-123", FolderLeft: false)).ShouldBe("Removed Northwind.Orders-fix-123.");
    }

    [Fact]
    public void SayTheWorktreeWasRemovedAndTheBranchKept()
    {
        Wording.Describe(new RemoveWorktreeOutcome.RemovedBranchNotDeleted("Northwind.Orders-fix-123", BranchName.From("fix-123"), "error: cannot lock ref", FolderLeft: false))
            .ShouldBe("Removed Northwind.Orders-fix-123; branch fix-123 kept: error: cannot lock ref");
    }

    [Fact]
    public void SayAWorktreeAndItsMergedBranchWereRemoved()
    {
        Wording.Describe(new RemoveWorktreeOutcome.RemovedAndDeletedBranch("Northwind.Orders-fix-123", BranchName.From("fix-123"), FolderLeft: false))
            .ShouldBe("Removed Northwind.Orders-fix-123 and deleted its merged branch fix-123.");
    }

    [Fact]
    public void SayAHandMadeBranchWasKept()
    {
        Wording.Describe(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", Branch, CreatedHere: false, FolderLeft: false))
            .ShouldBe("Removed Northwind.Orders-fix-123; branch fix-123 was not created here, so it is kept.");
    }

    [Fact]
    public void SayAnUnmergedBranchCreatedHereWasKept()
    {
        Wording.Describe(new RemoveWorktreeOutcome.BranchKept("Northwind.Orders-fix-123", Branch, CreatedHere: true, FolderLeft: false))
            .ShouldBe("Removed Northwind.Orders-fix-123; branch fix-123 is not merged.");
    }

    [Fact]
    public void SayALeftoverFolderWasDeleted()
    {
        Wording.Describe(new RemoveWorktreeOutcome.DeletedFolder("fix-service-tests")).ShouldBe("Deleted the folder fix-service-tests.");
    }

    [Fact]
    public void SayALeftoverFolderWasDeletedAndItsRegistrationPruned()
    {
        Wording.Describe(new RemoveWorktreeOutcome.DeletedFolderAndPruned("Northwind.Orders-stale", 1, "Northwind.Orders"))
            .ShouldBe("Deleted the folder Northwind.Orders-stale and pruned 1 stale registration from Northwind.Orders.");
    }

    [Fact]
    public void CountOnePrunedRegistration()
    {
        Wording.Describe(new PruneRepositoryOutcome(1, "Northwind.Orders")).ShouldBe("Pruned 1 stale registration from Northwind.Orders.");
    }

    [Fact]
    public void CountThePrunedRegistrations()
    {
        Wording.Describe(new PruneRepositoryOutcome(2, "Northwind.Orders")).ShouldBe("Pruned 2 stale registrations from Northwind.Orders.");
    }

    [Fact]
    public void SayAShellWasOpened()
    {
        Wording.Describe(new OpenShellOutcome("Northwind.Orders-fix-123")).ShouldBe("Opened a shell in Northwind.Orders-fix-123.");
    }

    // Folder keys.

    [Fact]
    public void SayAFolderPathWasCopied()
    {
        Wording.Describe(new FolderPathCopied(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-123"))
            .ShouldBe(@"Copied C:\Users\me\source\worktrees\Northwind.Orders-fix-123 to the clipboard.");
    }

    [Fact]
    public void SayTheClipboardWasBusy()
    {
        Wording.Describe(new ClipboardBusy()).ShouldBe("The clipboard is in use by another program; try again.");
    }

    [Fact]
    public void SayWhichEditorOpenedWhichFolder()
    {
        Wording.Describe(new OpenInEditorOutcome.Opened("Northwind.Orders", EditorChoice.VsCode)).ShouldBe("Opened Northwind.Orders in VS Code.");
        Wording.Describe(new OpenInEditorOutcome.Opened("Northwind.Orders", EditorChoice.Of(EditorPreset.Rider))).ShouldBe("Opened Northwind.Orders in Rider.");
        Wording.Describe(new OpenInEditorOutcome.Opened("Northwind.Orders", EditorChoice.Custom(@"C:\Tools\subl.exe", ["{folder}"]))).ShouldBe("Opened Northwind.Orders in subl.");
    }

    [Fact]
    public void SayWhichEditorCouldNotBeFound()
    {
        Wording.Describe(new OpenInEditorOutcome.EditorNotFound(EditorChoice.Of(EditorPreset.Rider)))
            .ShouldBe("Could not find Rider; choose another in Open folder with on the Config tab (3).");
        Wording.Describe(new OpenInEditorOutcome.EditorNotFound(EditorChoice.Custom(@"C:\Tools\subl.exe", ["{folder}"])))
            .ShouldBe("Could not find subl; choose another in Open folder with on the Config tab (3).");
    }

    [Fact]
    public void SayWhichEditorWouldNotStartAndWhy()
    {
        Wording.Describe(new OpenInEditorOutcome.EditorNotStarted(EditorChoice.Of(EditorPreset.Rider), "Access is denied."))
            .ShouldBe("Rider would not start: Access is denied. Choose another in Open folder with on the Config tab (3).");
        Wording.Describe(new OpenInEditorOutcome.EditorNotStarted(EditorChoice.Custom(@"C:\Tools\subl.exe", ["{folder}"]), "The specified executable is not a valid application for this OS platform"))
            .ShouldBe("subl would not start: The specified executable is not a valid application for this OS platform. Choose another in Open folder with on the Config tab (3).");
    }

    [Fact]
    public void SayTheFolderIsGone()
    {
        Wording.Describe(new OpenInEditorOutcome.FolderMissing("Northwind.Orders-fix-123")).ShouldBe("Northwind.Orders-fix-123 no longer exists, so nothing was opened.");
        Wording.Describe(new OpenInEditorOutcome.FileMissing("cader.log")).ShouldBe("cader.log does not exist yet, so nothing was opened. Diagnostic log on the Config tab turns it on.");
        Wording.Describe(new OpenInEditorOutcome.FileMissing("config.json")).ShouldBe("config.json does not exist yet, so nothing was opened.");
    }

    [Fact]
    public void SayASolutionWasOpened()
    {
        Wording.Describe(new OpenSolutionOutcome.Opened("Northwind.Orders.slnx")).ShouldBe("Opened Northwind.Orders.slnx.");
    }

    [Fact]
    public void SayNoApplicationOpensTheSolutionsType()
    {
        Wording.Describe(new OpenSolutionOutcome.NoApplication(".slnx")).ShouldBe("No application opens .slnx files; install one, or choose one in Windows' Default apps.");
    }

    [Fact]
    public void SayThePullRequestWasOpened()
    {
        Wording.Describe(new OpenPullRequestOutcome(PullRequestHost.AzureDevOps, 4521)).ShouldBe("Opened !4521 in the browser.");
        Wording.Describe(new OpenPullRequestOutcome(PullRequestHost.GitHub, 123)).ShouldBe("Opened #123 in the browser.");
    }
    // Tabs and starting.

    [Fact]
    public void NameTheColourOfTheNewTab()
    {
        Wording.Describe(new OpenTabOutcome.Opened(Listed.As("Fix flaky tests"), "Red", ColourReused: false)).ShouldBe("Opened Fix flaky tests in a red tab.");
    }

    [Fact]
    public void WarnWhenATabColourWasReused()
    {
        Wording.Describe(new OpenTabOutcome.Opened(Listed.As("Fix flaky tests"), "Red", ColourReused: true))
            .ShouldBe("Opened Fix flaky tests in a red tab (every palette colour is in use, so one was reused).");
    }

    [Fact]
    public void SayTheOpenTabWasSelected()
    {
        Wording.Describe(new OpenTabOutcome.SwitchedTo(Listed.As("Refund retry policy"))).ShouldBe("Switched to the tab of Refund retry policy.");
    }

    [Fact]
    public void SayTheOpenTabCouldNotBeFound()
    {
        Wording.Describe(new OpenTabOutcome.NotFound(Listed.As("Refund retry policy")))
            .ShouldBe("Refund retry policy is open in another tab, but it could not be found. Is it in another window?");
    }

    [Fact]
    public void SayASessionStartedAndWhereItsTabOpened()
    {
        Wording.Describe(new StartSessionOutcome.StartedAndOpened("Fix flaky tests", JobId.From("81cdb0f9"), new OpenTabOutcome.Opened(Listed.As("Fix flaky tests"), "Red", ColourReused: false), new BaseUpdate.Current()))
            .ShouldBe("Started Fix flaky tests (81cdb0f9). Opened Fix flaky tests in a red tab.");
    }

    [Fact]
    public void SayASessionStartedWhenItsTabWasRefused()
    {
        Wording.Describe(new StartSessionOutcome.StartedWithoutATab("Fix flaky tests", JobId.From("81cdb0f9"), new BaseUpdate.Current()))
            .ShouldBe("Started Fix flaky tests (81cdb0f9). Windows Terminal would not open its tab: Enter on its row opens one.");
    }

    [Fact]
    public void SayOriginCouldNotBeFetchedAfterTheStartedWords()
    {
        BaseUpdate notFetched = new BaseUpdate.NotFetched(RemoteBranch.From("origin/main"), "git fetch origin +refs/heads/main:refs/remotes/origin/main failed: fatal: unable to access 'https://github.com/northwind/Northwind.Orders.git/': Could not resolve host: github.com");

        Wording.Describe(new StartSessionOutcome.StartedAndOpened("fix-123", JobId.From("81cdb0f9"), new OpenTabOutcome.Opened(Listed.As("fix-123"), "Red", ColourReused: false), notFetched))
            .ShouldBe("Started fix-123 (81cdb0f9). Opened fix-123 in a red tab. Could not fetch origin, so the worktree branched from origin/main as last fetched: git fetch origin +refs/heads/main:refs/remotes/origin/main failed: fatal: unable to access 'https://github.com/northwind/Northwind.Orders.git/': Could not resolve host: github.com");
    }

    /// <summary>The reasons git gives on two lines when a remote needs signing in (the owner's spike, 14 November 2026), on the one line the status line wraps.</summary>
    [Fact]
    public void PutAReasonOfSeveralLinesOnOne()
    {
        BaseUpdate notFetched = new BaseUpdate.NotFetched(RemoteBranch.From("origin/main"), "git fetch origin +refs/heads/main:refs/remotes/origin/main failed: fatal: Cannot prompt because user interactivity has been disabled.\nfatal: could not read Username for 'https://gitlab.com': terminal prompts disabled");

        Wording.Describe(new StartSessionOutcome.StartedAndOpened("fix-123", JobId.From("81cdb0f9"), new OpenTabOutcome.Opened(Listed.As("fix-123"), "Red", ColourReused: false), notFetched))
            .ShouldEndWith("as last fetched: git fetch origin +refs/heads/main:refs/remotes/origin/main failed: fatal: Cannot prompt because user interactivity has been disabled. fatal: could not read Username for 'https://gitlab.com': terminal prompts disabled");
    }

    [Fact]
    public void SayWhichWorktreeHasTheBranchThatWasNotFastForwarded()
    {
        BaseUpdate elsewhere = new BaseUpdate.NotFastForwarded(BranchName.From("main"), new FastForwardRefusal.CheckedOutElsewhere(FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Orders-main")));

        Wording.Describe(new StartSessionOutcome.StartedAndOpened("fix-123", JobId.From("81cdb0f9"), new OpenTabOutcome.Opened(Listed.As("fix-123"), "Red", ColourReused: false), elsewhere))
            .ShouldBe("Started fix-123 (81cdb0f9). Opened fix-123 in a red tab. main is checked out in Northwind.Orders-main, so it was not fast-forwarded.");
    }

    [Fact]
    public void SayWhyGitRefusedToFastForward()
    {
        BaseUpdate refused = new BaseUpdate.NotFastForwarded(BranchName.From("main"), new FastForwardRefusal.Refused("git merge --ff-only refs/remotes/origin/main failed: error: Your local changes to the following files would be overwritten by merge:\n\tREADME.md\nPlease commit your changes or stash them before you merge.\nAborting"));

        Wording.Describe(new StartSessionOutcome.StartedAndOpened("fix-123", JobId.From("81cdb0f9"), new OpenTabOutcome.Opened(Listed.As("fix-123"), "Red", ColourReused: false), refused))
            .ShouldBe("Started fix-123 (81cdb0f9). Opened fix-123 in a red tab. main could not be fast-forwarded: git merge --ff-only refs/remotes/origin/main failed: error: Your local changes to the following files would be overwritten by merge: README.md Please commit your changes or stash them before you merge. Aborting");
    }

    [Fact]
    public void SayHowToTrustAFolderBeforeStartingInIt()
    {
        Wording.Describe(new StartSessionOutcome.NotTrusted("fix-tests", FolderPath.From(@"C:\repos\Northwind.Orders")))
            .ShouldBe("Could not start: Northwind.Orders is not trusted yet. Run claude in it and accept the trust prompt, then press n in Cader.");
    }

    [Fact]
    public void SayHowToComeBackOnceATrustTabIsOpen()
    {
        Wording.Describe(new OpenTrustTabOutcome("Northwind.Orders", TrustReturn.NewSession))
            .ShouldBe("Opened a tab in Northwind.Orders: accept Claude Code's trust prompt there, exit Claude Code, then press n in Cader.");
        Wording.Describe(new OpenTrustTabOutcome("Northwind.Orders", TrustReturn.Wizard))
            .ShouldBe("Opened a tab in Northwind.Orders: accept Claude Code's trust prompt there, exit Claude Code, then press F5 in Cader's wizard.");
    }

    [Fact]
    public void SayWhyAStartFailed()
    {
        Wording.Describe(new StartSessionOutcome.Failed("supervisor not running")).ShouldBe("Could not start: supervisor not running");
    }

    // cader here.

    [Fact]
    public void SayWhereHereStartedTheSession()
    {
        Wording.Here(new LaunchOutcome.Started(JobId.From("81cdb0f9"), new BaseUpdate.Current(), LaunchSteps.WithoutANewWorktree(SessionName.From("fix-tests"))), "fix-tests", @"C:\repos\Northwind.Orders")
            .ShouldBe(@"Started fix-tests (81cdb0f9) in C:\repos\Northwind.Orders.");
    }

    [Fact]
    public void TellHereToTrustTheFolderFirst()
    {
        Wording.Here(new LaunchOutcome.WorkspaceNotTrusted(), "fix-tests", @"C:\repos\Northwind.Orders")
            .ShouldBe(@"Could not start: C:\repos\Northwind.Orders is not trusted yet. Run claude here once and accept the prompt.");
    }

    [Fact]
    public void SayWhyHereCouldNotStart()
    {
        Wording.Here(new LaunchOutcome.Failed("something broke"), "fix-tests", @"C:\repos\Northwind.Orders")
            .ShouldBe("Could not start: something broke");
    }

    [Fact]
    public void SayWhatBecameOfAProblemReport()
    {
        Wording.Describe(new ProblemReportOutcome.Opened()).ShouldBe("Opened a problem report in your browser; describe the problem there and submit it.");
        Wording.Describe(new ProblemReportOutcome.Copied()).ShouldBe("Copied the problem report to the clipboard.");
        Wording.Describe(new ProblemReportOutcome.NotOpened("No application is associated with the address."))
            .ShouldBe("Could not open the browser: No application is associated with the address. Press ! and choose Copy text instead.");
    }

    [Fact]
    public void SayAStopClaudeRefused()
    {
        Wording.Describe(new StopSessionOutcome.NotStopped(Listed.As("fix-123"), "Session 81cdb0f9 not found")).ShouldBe("Could not stop fix-123: Session 81cdb0f9 not found");
    }

    [Fact]
    public void SayARenameWhoseJobCouldNotBeRemoved()
    {
        Wording.Describe(new RenameSessionOutcome.NotRemoved(Listed.As("fix-123"), "Session 81cdb0f9 not found"))
            .ShouldBe("Could not rename fix-123: Session 81cdb0f9 not found; it is still listed under its old name.");
    }

    [Fact]
    public void NameASessionWhoseJobCouldNotBeRemovedWhenResuming()
    {
        Wording.Describe(new ResumeSessionsOutcome(0, 1, [new ResumeNote.NotRemoved(Listed.As("fix-123"), "Session 81cdb0f9 not found")]))
            .ShouldContain("fix-123: could not remove its job (Session 81cdb0f9 not found), so it was not resumed");
    }

    [Fact]
    public void SayADeleteClaudeRefused()
    {
        Wording.Describe(new DeleteSessionOutcome.NotDeleted(Listed.As("fix-123"), "Session 81cdb0f9 not found", TabClosed: false)).ShouldBe("Could not delete fix-123: Session 81cdb0f9 not found");
    }
}