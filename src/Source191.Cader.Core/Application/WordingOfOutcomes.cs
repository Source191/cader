using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>The sentences for what handlers and <c>cader here</c> report; <c>WordingOfOutcomesShould</c> holds each one.</summary>
public static partial class Wording
{
    public static string Describe(Outcome outcome)
    {
        return outcome switch
        {
            StopSessionOutcome.Stopped { TabClosed: true } stopped => $"Stopped {Name(stopped.Name)} and closed its tab.",
            StopSessionOutcome.Stopped stopped => $"Stopped {Name(stopped.Name)}.",
            StopSessionOutcome.NotStopped refused => $"Could not stop {Name(refused.Name)}: {refused.Failure}",
            AdoptSessionOutcome adopt => Describe(adopt),
            RenameSessionOutcome rename => Describe(rename),
            DescribeSessionOutcome describe => Describe(describe),
            CloseEmptyTerminalsOutcome close => Describe(close),
            ResumeSessionsOutcome resume => Describe(resume),
            DeleteSessionOutcome deletion => Describe(deletion),
            DeleteBranchOutcome => "Branch deleted.",
            RemoveWorktreeOutcome removal => Describe(removal),
            TidyUpOutcome tidied => TidyUpWords(tidied),
            PruneRepositoryOutcome prune => $"Pruned {Registrations(prune.Pruned)} from {prune.RepositoryName}.",
            OpenShellOutcome shell => $"Opened a shell in {shell.FolderName}.",
            OpenTrustTabOutcome trust => $"Opened a tab in {trust.FolderName}: accept Claude Code's trust prompt there, exit Claude Code, then {ComeBack(trust.Return)}.",
            FolderPathCopied copied => $"Copied {copied.Path} to the clipboard.",
            ClipboardBusy => "The clipboard is in use by another program; try again.",
            OpenSolutionOutcome.Opened solution => $"Opened {solution.FileName}.",
            OpenSolutionOutcome.NoApplication none => $"No application opens {none.Extension} files; install one, or choose one in Windows' Default apps.",
            OpenPullRequestOutcome opened => $"Opened {PullRequestNumber(opened.Host, opened.Number)} in the browser.",
            OpenInEditorOutcome editor => Describe(editor),
            OpenTabOutcome tab => Describe(tab),
            StartSessionOutcome start => Describe(start),
            SaveSettingsOutcome => "Settings saved.",
            ResetSettingsOutcome { Target: ResetTarget.Everything } => "Every setting is back to its default.",
            ResetSettingsOutcome reset => $"{SettingName(reset.Target)} is back to its default.",
            RenameAccountOutcome.Renamed renamed => $"Account {renamed.OldLabel.Value} is now {renamed.NewLabel.Value}.",
            RenameAccountOutcome.Unchanged unchanged => $"Account {unchanged.Label.Value} keeps its label.",
            ToggleUpdateCheckOutcome toggled => toggled.On ? "The update check is on: GitHub is asked once a day and when you press U." : "The update check is off.",
            ClearDiagnosticLogOutcome cleared => Describe(cleared),
            ToggleTabProfileOutcome profile => profile.On ? "New session tabs now run your PowerShell profile first." : "New session tabs now start without your PowerShell profile.",
            ToggleDiagnosticLogOutcome logged => logged.On ? $"The diagnostic log is on: it is now written to {logged.File}." : "The diagnostic log is off.",
            ProblemReportOutcome.Opened => "Opened a problem report in your browser; describe the problem there and submit it.",
            ProblemReportOutcome.NotOpened notOpened => $"Could not open the browser: {notOpened.Reason} Press ! and choose Copy text instead.",
            ProblemReportOutcome.Copied => "Copied the problem report to the clipboard.",
            UpdateStartedOutcome update => $"Updating to {update.Newest} in a new tab; it starts again there when it is done.",
            WingetMissingOutcome missing => $"winget was not found on the PATH, so Cader cannot install {missing.Newest} itself; download it from {ReleasePage.For(missing.Newest)}",
            UpdateByHandOutcome.Opened hand => $"This copy of Cader cannot update itself: download {hand.Newest} from the release page now open in the browser.",
            UpdateByHandOutcome.NotOpened failed => $"The {failed.Newest} release page did not open: {failed.Reason}",
            UpdateByHandOutcome.LocalBuild => @"This is a local build: rerun tools\install-local.ps1 to update it.",
            _ => outcome.ToString(),
        };
    }

    /// <summary>How the status line marks what a handler reports; a case with no arm here is a notice.</summary>
    public static StatusTone ToneOf(Outcome outcome)
    {
        return outcome switch
        {
            StopSessionOutcome.NotStopped => StatusTone.Failure,
            StopSessionOutcome => StatusTone.Success,
            AdoptSessionOutcome adopt => ToneOf(adopt),
            RenameSessionOutcome rename => ToneOf(rename),
            DescribeSessionOutcome => StatusTone.Success,
            CloseEmptyTerminalsOutcome close => ToneOf(close),
            ResumeSessionsOutcome resume => resume.Resumed == resume.Chosen && resume.Notes.Count == 0 ? StatusTone.Success : StatusTone.Notice,
            DeleteSessionOutcome deletion => ToneOf(deletion),
            DeleteBranchOutcome => StatusTone.Success,
            RemoveWorktreeOutcome removal => ToneOf(removal),
            TidyUpOutcome tidied => TidyUpTone(tidied),
            PruneRepositoryOutcome => StatusTone.Success,
            OpenShellOutcome => StatusTone.Success,
            OpenTrustTabOutcome => StatusTone.Success,
            FolderPathCopied => StatusTone.Success,
            ClipboardBusy => StatusTone.Notice,
            OpenSolutionOutcome.Opened => StatusTone.Success,
            OpenSolutionOutcome.NoApplication => StatusTone.Failure,
            OpenPullRequestOutcome => StatusTone.Success,
            OpenInEditorOutcome editor => ToneOf(editor),
            OpenTabOutcome tab => ToneOf(tab),
            StartSessionOutcome start => ToneOf(start),
            SaveSettingsOutcome or ResetSettingsOutcome => StatusTone.Success,
            RenameAccountOutcome.Renamed => StatusTone.Success,
            RenameAccountOutcome.Unchanged => StatusTone.Hint,
            ToggleUpdateCheckOutcome => StatusTone.Success,
            ToggleDiagnosticLogOutcome => StatusTone.Success,
            ToggleTabProfileOutcome => StatusTone.Success,
            ClearDiagnosticLogOutcome.Cleared => StatusTone.Success,
            ClearDiagnosticLogOutcome.NothingToClear => StatusTone.Hint,
            ClearDiagnosticLogOutcome => StatusTone.Notice,
            ProblemReportOutcome.Opened => StatusTone.Success,
            ProblemReportOutcome.NotOpened => StatusTone.Failure,
            ProblemReportOutcome.Copied => StatusTone.Success,
            UpdateStartedOutcome => StatusTone.Success,
            WingetMissingOutcome => StatusTone.Failure,
            UpdateByHandOutcome.Opened or UpdateByHandOutcome.LocalBuild => StatusTone.Notice,
            UpdateByHandOutcome.NotOpened => StatusTone.Failure,
            _ => StatusTone.Notice,
        };
    }

    private static StatusTone ToneOf(AdoptSessionOutcome outcome)
    {
        return outcome switch
        {
            AdoptSessionOutcome.Moved => StatusTone.Success,
            AdoptSessionOutcome.Failed => StatusTone.Failure,
            _ => StatusTone.Notice,
        };
    }

    private static StatusTone ToneOf(RenameSessionOutcome outcome)
    {
        return outcome switch
        {
            RenameSessionOutcome.Renamed => StatusTone.Success,
            RenameSessionOutcome.RenamedWithoutItsTab => StatusTone.Notice,
            RenameSessionOutcome.Restored or RenameSessionOutcome.Unsupervised or RenameSessionOutcome.NotRemoved => StatusTone.Failure,
            _ => StatusTone.Notice,
        };
    }

    private static StatusTone ToneOf(DeleteSessionOutcome outcome)
    {
        return outcome switch
        {
            DeleteSessionOutcome.RemovedWorktreeAndBranch { FolderLeft: true } or DeleteSessionOutcome.BranchNotMerged { FolderLeft: true } => StatusTone.Notice,
            DeleteSessionOutcome.Deleted or DeleteSessionOutcome.RemovedWorktreeAndBranch or DeleteSessionOutcome.BranchNotMerged => StatusTone.Success,
            DeleteSessionOutcome.RemovedWorktree removed => ToneOf(removed.Worktree),
            DeleteSessionOutcome.NotDeleted => StatusTone.Failure,
            _ => StatusTone.Notice,
        };
    }

    private static StatusTone ToneOf(RemoveWorktreeOutcome outcome)
    {
        return outcome switch
        {
            RemoveWorktreeOutcome.Refused or RemoveWorktreeOutcome.InUse or RemoveWorktreeOutcome.RemovedBranchNotDeleted => StatusTone.Notice,
            RemoveWorktreeOutcome.Removed { FolderLeft: true } or RemoveWorktreeOutcome.RemovedAndDeletedBranch { FolderLeft: true } or RemoveWorktreeOutcome.BranchKept { FolderLeft: true } => StatusTone.Notice,
            _ => StatusTone.Success,
        };
    }

    private static StatusTone ToneOf(OpenInEditorOutcome outcome)
    {
        return outcome switch
        {
            OpenInEditorOutcome.Opened => StatusTone.Success,
            OpenInEditorOutcome.EditorNotFound or OpenInEditorOutcome.EditorNotStarted => StatusTone.Failure,
            _ => StatusTone.Notice,
        };
    }

    private static StatusTone ToneOf(OpenTabOutcome outcome)
    {
        return outcome switch
        {
            OpenTabOutcome.Opened { ColourReused: false } or OpenTabOutcome.SwitchedTo => StatusTone.Success,
            _ => StatusTone.Notice,
        };
    }

    /// <summary>Done only when every empty tab was closed and no session was skipped or gone.</summary>
    private static StatusTone ToneOf(CloseEmptyTerminalsOutcome outcome)
    {
        bool closedSome = outcome.Closed.Count > 0 || outcome.Ended.Count > 0;
        bool leftSome = outcome.Skipped.Count > 0 || outcome.Gone.Count > 0;

        return closedSome && !leftSome ? StatusTone.Success : StatusTone.Notice;
    }

    /// <summary>A started session whose base was not brought up to date is part of what was asked, so a notice: an opened tab never reads worse.</summary>
    private static StatusTone ToneOf(StartSessionOutcome outcome)
    {
        return outcome switch
        {
            StartSessionOutcome.StartedAndOpened { Update: BaseUpdate.Current } opened => ToneOf(opened.Tab),
            StartSessionOutcome.NotTrusted or StartSessionOutcome.Failed => StatusTone.Failure,
            StartSessionOutcome.StartedWithoutATab => StatusTone.Notice,
            _ => StatusTone.Notice,
        };
    }

    /// <summary>What <c>cader here</c> prints after the start: where it started, or why it could not.</summary>
    public static string Here(LaunchOutcome outcome, string name, string directory)
    {
        return outcome switch
        {
            LaunchOutcome.Started started => $"Started {name} ({started.JobId}) in {directory}.",
            LaunchOutcome.WorkspaceNotTrusted => $"Could not start: {directory} is not trusted yet. Run claude here once and accept the prompt.",
            LaunchOutcome.Failed failed => $"Could not start: {failed.Message}",
        };
    }

    /// <summary>Where another editor is chosen, named after any editor problem the editor key reports.</summary>
    private const string DiagnosticLogFileName = "cader.log";

    private const string WhereEditorsAreChosen = "in Open folder with on the Config tab (3)";

    /// <summary>The log is the one file that can be missing until a setting writes it.</summary>
    private static string WhereTheLogComesFrom(string fileName) => string.Equals(fileName, DiagnosticLogFileName, StringComparison.Ordinal) ? " Diagnostic log on the Config tab turns it on." : string.Empty;

    private static string Describe(ClearDiagnosticLogOutcome outcome)
    {
        return outcome switch
        {
            ClearDiagnosticLogOutcome.Cleared cleared => $"Deleted {Count(cleared.Files, "log file")} ({FileSize(cleared.Bytes)}); the events kept for a problem report are unchanged.",
            ClearDiagnosticLogOutcome.NothingToClear => "There is no log file to delete.",
            ClearDiagnosticLogOutcome.PartlyCleared partly => $"Deleted {Count(partly.Files, "log file")} ({FileSize(partly.Bytes)}), but {partly.Kept} could not be deleted: another program may have it open, so try again.",
            ClearDiagnosticLogOutcome.NoneCleared none => $"No log file could be deleted: another program may have {(none.Kept == 1 ? "it" : "them")} open, so try again.",
            _ => outcome.ToString(),
        };
    }

    private static string Describe(OpenInEditorOutcome outcome)
    {
        return outcome switch
        {
            OpenInEditorOutcome.Opened opened => $"Opened {opened.FolderName} in {EditorName(opened.Editor)}.",
            OpenInEditorOutcome.EditorNotFound missing => $"Could not find {EditorName(missing.Editor)}; choose another {WhereEditorsAreChosen}.",
            OpenInEditorOutcome.EditorNotStarted refused => $"{EditorName(refused.Editor)} would not start: {refused.Reason.Trim().TrimEnd('.')}. Choose another {WhereEditorsAreChosen}.",
            OpenInEditorOutcome.FolderMissing gone => $"{gone.FolderName} no longer exists, so nothing was opened.",
            OpenInEditorOutcome.FileMissing absent => $"{absent.FileName} does not exist yet, so nothing was opened.{WhereTheLogComesFrom(absent.FileName)}",
            _ => outcome.ToString(),
        };
    }

    private static string Describe(AdoptSessionOutcome outcome)
    {
        return outcome switch
        {
            AdoptSessionOutcome.NoMessages empty =>
                $"{Name(empty.Name)} has no messages yet, so there is nothing to move. Send it something in its tab first, or close that tab and start a session here.",
            AdoptSessionOutcome.Moved { TabClosed: true } moved => $"Moved {Name(moved.Name)} into the background and closed its old tab.",
            AdoptSessionOutcome.Moved moved => $"Moved {Name(moved.Name)} into the background.",
            AdoptSessionOutcome.Failed failed => $"Could not move {Name(failed.Name)} into the background: {failed.Message}",
            AdoptSessionOutcome.ProcessGone gone => $"Could not move {Name(gone.Name)}: it no longer runs under its listed process. Refresh and try again.",
            _ => outcome.ToString(),
        };
    }

    private static string Describe(RenameSessionOutcome outcome)
    {
        return outcome switch
        {
            RenameSessionOutcome.NoMessages empty => $"{Name(empty.Name)} has no messages yet, so it cannot be renamed; send it something first.",
            RenameSessionOutcome.Renamed { TabMoved: true } renamed => $"Renamed {Name(renamed.OldName)} to {renamed.NewName.Value} and moved its tab; it restarts idle and keeps its conversation.",
            RenameSessionOutcome.Renamed renamed => $"Renamed {Name(renamed.OldName)} to {renamed.NewName.Value}; it restarts idle and keeps its conversation.",
            RenameSessionOutcome.RenamedWithoutItsTab renamed =>
                $"Renamed {Name(renamed.OldName)} to {renamed.NewName.Value}; it restarts idle and keeps its conversation, but Windows Terminal would not reopen its tab: Enter opens a new one.",
            RenameSessionOutcome.Restored { TabClosed: true } restored => $"Could not rename {Name(restored.OldName)}: {restored.Failure}; it is back under its old name and its tab is closed: Enter opens a new one.",
            RenameSessionOutcome.Restored restored => $"Could not rename {Name(restored.OldName)}: {restored.Failure}; it is back under its old name.",
            RenameSessionOutcome.NotRemoved kept => $"Could not rename {Name(kept.OldName)}: {kept.Failure}; it is still listed under its old name.",
            RenameSessionOutcome.Unsupervised lost =>
                $"Could not rename {Name(lost.OldName)}: {lost.Failure}; resume it with claude --bg --resume {lost.SessionId} ({lost.RestoreFailure}).",
            _ => outcome.ToString(),
        };
    }

    private static string Describe(CloseEmptyTerminalsOutcome outcome)
    {
        IEnumerable<string> skipped = outcome.Skipped.Select(session => $"{Name(session.Name)} has messages (press b to move it into the background)")
            .Concat(outcome.Gone.Select(name => $"{Name(name)} no longer runs under its listed process (refresh and try again)"));
        if (outcome.Closed.Count == 0 && outcome.Ended.Count == 0)
        {
            return skipped.Any() ? $"Nothing closed: {string.Join("; ", skipped)}." : "Nothing to close.";
        }

        List<string> parts = [];
        if (outcome.Closed.Count > 0)
        {
            parts.Add($"Closed {Count(outcome.Closed.Count, "tab")}: {string.Join(", ", outcome.Closed.Select(Name))}.");
        }

        if (outcome.Ended.Count > 0)
        {
            parts.Add($"Ended {Count(outcome.Ended.Count, "session")}: {string.Join(", ", outcome.Ended.Select(Name))} (not in a Windows Terminal tab, so nothing to close).");
        }

        if (skipped.Any())
        {
            parts.Add($"Skipped: {string.Join("; ", skipped)}.");
        }

        return string.Join(' ', parts);
    }

    private static string Describe(ResumeSessionsOutcome outcome)
    {
        IEnumerable<string> notes = outcome.Notes.Select(note => note switch
        {
            ResumeNote.NeverSentAMessage => $"{Name(note.Name)}: never sent a message, so there is nothing to resume; d deletes it",
            ResumeNote.NotRemoved kept => $"{Name(note.Name)}: could not remove its job ({kept.Failure}), so it was not resumed",
            ResumeNote.Failed failed => $"{Name(note.Name)}: {failed.Failure}; resume it with claude --bg --resume {failed.SessionId.Value}",
        });
        string suffix = outcome.Notes.Count == 0 ? string.Empty : $" Notes: {string.Join("; ", notes)}";

        string tabs = outcome.Resumed == 0 ? string.Empty : ", each in its own tab";

        return $"Resumed {outcome.Resumed} of {outcome.Chosen}{tabs}.{suffix}";
    }

    private static string Describe(DeleteSessionOutcome outcome)
    {
        return outcome switch
        {
            DeleteSessionOutcome.NotDeleted kept => $"Could not delete {Name(kept.Name)}: {kept.Failure}",
            DeleteSessionOutcome.Deleted deleted => $"{Gone(deleted, deleted.Name)}.",
            DeleteSessionOutcome.KeptWorktree { Reason: RemovalReason.LeftoverFilesWouldBeLost } kept => $"{Gone(kept, kept.Name)}; kept its worktree because {Describe(kept.Reason)}; force remove (D) on the Worktrees tab deletes it.",
            DeleteSessionOutcome.KeptWorktree kept => $"{Gone(kept, kept.Name)}; kept its worktree because {Describe(kept.Reason)}.",
            DeleteSessionOutcome.RemovedWorktreeAndBranch removed => $"{Gone(removed, removed.Name)}{(removed.TabClosed ? "," : string.Empty)} and removed the worktree and branch {removed.Branch}.{FolderLeft(removed.FolderLeft)}",
            DeleteSessionOutcome.BranchNotMerged unmerged => $"{Gone(unmerged, unmerged.Name)}{(unmerged.TabClosed ? "," : string.Empty)} and removed the worktree; branch {unmerged.Branch.Branch} is not merged.{FolderLeft(unmerged.FolderLeft)}",
            DeleteSessionOutcome.RemovedWorktree removed => $"{Gone(removed, removed.Name)}; {Lowered(Describe(removed.Worktree))}",
            DeleteSessionOutcome.WorktreeInUse inUse => $"{Gone(inUse, inUse.Name)}; its worktree folder {inUse.FolderName} is still in use by a tab or program: close it and remove the folder from the worktrees view.",
            _ => outcome.ToString(),
        };
    }

    private static string Describe(RemoveWorktreeOutcome outcome)
    {
        return outcome switch
        {
            RemoveWorktreeOutcome.Refused refused => $"Not removed: {Describe(refused.Reason)}.",
            RemoveWorktreeOutcome.InUse inUse => $"Not removed: the folder {inUse.FolderName} is still in use by a tab or program; close it and remove again.",
            RemoveWorktreeOutcome.Removed removed => $"Removed {removed.FolderName}.{FolderLeft(removed.FolderLeft)}",
            RemoveWorktreeOutcome.RemovedAndDeletedBranch removed => $"Removed {removed.FolderName} and deleted its merged branch {removed.Branch}.{FolderLeft(removed.FolderLeft)}",
            RemoveWorktreeOutcome.RemovedBranchNotDeleted refused => $"Removed {refused.FolderName}; branch {refused.Branch} kept: {refused.Failure}{FolderLeft(refused.FolderLeft)}",
            RemoveWorktreeOutcome.BranchKept { CreatedHere: true } kept => $"Removed {kept.FolderName}; branch {kept.Branch.Branch} is not merged.{FolderLeft(kept.FolderLeft)}",
            RemoveWorktreeOutcome.BranchKept kept => $"Removed {kept.FolderName}; branch {kept.Branch.Branch} was not created here, so it is kept.{FolderLeft(kept.FolderLeft)}",
            RemoveWorktreeOutcome.DeletedFolder deleted => $"Deleted the folder {deleted.FolderName}.",
            RemoveWorktreeOutcome.DeletedFolderAndPruned pruned =>
                $"Deleted the folder {pruned.FolderName} and pruned {Registrations(pruned.Pruned)} from {pruned.RepositoryName}.",
            _ => outcome.ToString(),
        };
    }

    private static string Describe(OpenTabOutcome outcome)
    {
        return outcome switch
        {
            OpenTabOutcome.Opened { ColourReused: true } opened =>
                $"Opened {Name(opened.Name)} in a {opened.Colour.ToLowerInvariant()} tab (every palette colour is in use, so one was reused).",
            OpenTabOutcome.Opened opened => $"Opened {Name(opened.Name)} in a {opened.Colour.ToLowerInvariant()} tab.",
            OpenTabOutcome.SwitchedTo switched => $"Switched to the tab of {Name(switched.Name)}.",
            OpenTabOutcome.NotFound missing => $"{Name(missing.Name)} is open in another tab, but it could not be found. Is it in another window?",
            _ => outcome.ToString(),
        };
    }

    private static string Describe(StartSessionOutcome outcome)
    {
        return outcome switch
        {
            StartSessionOutcome.StartedAndOpened opened => $"{Started(opened.Name, opened.JobId.Value)} {Describe(opened.Tab)}{Updated(opened.Update)}",
            StartSessionOutcome.StartedWithoutATab tabless =>
                $"{Started(tabless.Name, tabless.JobId.Value)} Windows Terminal would not open its tab: Enter on its row opens one.{Updated(tabless.Update)}",
            StartSessionOutcome.NotTrusted untrusted =>
                $"Could not start: {untrusted.Repository.Name} is not trusted yet. Run claude in it and accept the trust prompt, then press n in Cader.",
            StartSessionOutcome.Failed failed => $"Could not start: {failed.Message}",
            _ => outcome.ToString(),
        };
    }

    private static string Started(string name, string jobId) => $"Started {name} ({jobId}).";

    /// <summary>What was not brought up to date before the worktree branched, as a sentence after the started words; nothing when it all was.</summary>
    private static string Updated(BaseUpdate update)
    {
        return update switch
        {
            BaseUpdate.Current => string.Empty,
            BaseUpdate.NotFetched notFetched => $" Could not fetch {notFetched.Base.Remote}, so the worktree branched from {notFetched.Base.Value} as last fetched: {OneLine(notFetched.Reason)}",
            BaseUpdate.NotFastForwarded { Refusal: FastForwardRefusal.CheckedOutElsewhere elsewhere } kept => $" {kept.Branch.Value} is checked out in {elsewhere.Folder.Name}, so it was not fast-forwarded.",
            BaseUpdate.NotFastForwarded { Refusal: FastForwardRefusal.Refused refused } kept => $" {kept.Branch.Value} could not be fast-forwarded: {OneLine(refused.Reason)}",
        };
    }

    /// <summary>Git's words, which can run over several lines and indent with tabs, on the one line the status line wraps.</summary>
    private static string OneLine(string reason) => string.Join(' ', reason.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static string Registrations(int number) => number == 1 ? "1 stale registration" : $"{number} stale registrations";

    /// <summary>The sentence after a removal whose worktree git removed but whose folder a tab or program still holds.</summary>
    private static string FolderLeft(bool left) => left
        ? " The worktree's folder was left because a tab or program still has it open; close that and remove it from the worktrees view."
        : string.Empty;

    private static string Count(int number, string noun) => number == 1 ? $"1 {noun}" : $"{number} {noun}s";

    private static string EditorName(EditorChoice editor) => editor.Preset == EditorPreset.Custom ? Path.GetFileNameWithoutExtension(editor.Executable) : Describe(editor.Preset);

    /// <summary>How a delete sentence opens: the session deleted, and its tab closed when there was one.</summary>
    private static string Gone(DeleteSessionOutcome outcome, ListedName name) => outcome.TabClosed ? $"Deleted {Name(name)} and closed its tab" : $"Deleted {Name(name)}";

    /// <summary>A sentence carried on after a semicolon, a removal's and never empty: its first letter lowered.</summary>
    private static string Lowered(string sentence) => char.ToLowerInvariant(sentence[0]) + sentence[1..];
}