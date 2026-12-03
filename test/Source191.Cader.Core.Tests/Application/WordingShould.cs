using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Reporting;
using Source191.Cader.Application.TerminalSetup;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using Sessions = Source191.Cader.Core.Tests.Application.Actions.SessionTestData;
using Worktrees = Source191.Cader.Core.Tests.Application.Actions.WorktreeTestData;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>
/// Every sentence the console shows, verbatim, with the facts that produce it: one fact per status message case, dialog question,
/// working text and help text. A new status message case needs a fact here; nothing else checks that its words exist.
/// </summary>
public sealed class WordingShould
{
    private const string FixedFolder = @"C:\Users\me\source\repos\Northwind.Orders-fix-123";

    private static readonly Session.Background Job = Sessions.Job(Sessions.Repository);
    private static readonly Session.Interactive Terminal = Sessions.Terminal("fix-123", 4242);
    private static readonly WorktreeRow Worktree = Worktrees.Row(WorktreeHealthKind.Ok);

    [Fact]
    public void MarkARefreshDim()
    {
        TextPart ok = new("5 ok", TextTone.Plain);
        TextPart changes = new("2 with changes", TextTone.Amber);

        Wording.CountsLine([ok, changes], refreshing: false).ShouldBe([ok, Wording.Dot, changes]);
        Wording.CountsLine([ok, changes], refreshing: true).ShouldBe([ok, Wording.Dot, changes, new TextPart(" ", TextTone.Plain), new TextPart("↻", TextTone.Grey)]);
        Wording.CountsLine([], refreshing: true).ShouldBe([new TextPart("↻", TextTone.Grey)], "a first load has no counts to follow");
        Wording.CountsLine([], refreshing: false).ShouldBeEmpty();
    }

    public static TheoryData<Type> StatusMessageCases => [.. typeof(StatusMessage).GetNestedTypes().Where(type => type.IsAssignableTo(typeof(StatusMessage)))];

    [Theory]
    [MemberData(nameof(StatusMessageCases))]
    public void HaveWordsForEveryStatusMessageCase(Type type)
    {
        StatusMessage message = (StatusMessage)Fixtures.Build(type);

        Wording.Describe(message).ShouldNotBe(message.ToString(), $"{type.Name} has no arm in Wording.Describe");
    }

    // Standing messages.

    [Fact]
    public void NameANamedSession()
    {
        Wording.Name(Listed.As("fix-123")).ShouldBe("fix-123");
    }

    [Fact]
    public void NameAnUnnamedSessionAsBlank()
    {
        Wording.Name(Listed.None()).ShouldBe(string.Empty);
    }

    [Fact]
    public void SayNothingForNoStatusMessage()
    {
        Wording.Describe(StatusMessage.None).ShouldBe(string.Empty);
    }

    // The sessions view.

    [Fact]
    public void SayNoSessionIsSelected()
    {
        Wording.Describe(new StatusMessage.NoSessionSelected()).ShouldBe("No session selected.");
    }

    [Fact]
    public void ExplainATerminalSessionWithMessages()
    {
        Wording.Describe(new StatusMessage.RunsInOwnTerminal(Listed.As("fix-123"), HasTranscript: true))
            .ShouldBe("fix-123 runs in its own terminal. Press b to move it into the background (its old tab closes), or type /bg there.");
    }

    [Fact]
    public void ExplainATerminalSessionWithoutMessages()
    {
        Wording.Describe(new StatusMessage.RunsInOwnTerminal(Listed.As("fix-123"), HasTranscript: false))
            .ShouldBe("fix-123 runs in its own terminal and has no messages yet. d closes its tab, C closes every such tab, or send it something there and press b.");
    }

    [Fact]
    public void SayASessionNeverSentAMessageHasNothingToResume()
    {
        Wording.Describe(new StatusMessage.NeverSentAMessage(Listed.As("fix-123"))).ShouldBe("fix-123 has nothing to resume: it was never sent a message. d deletes it.");
    }

    [Fact]
    public void DescribeAFolderGone()
    {
        Wording.Describe(new StatusMessage.FolderGone(Listed.As("fix-123"))).ShouldBe("fix-123's folder no longer exists, so nothing was resumed. d deletes it.");
    }

    [Fact]
    public void SayThereAreNoEmptyTerminals()
    {
        Wording.Describe(new StatusMessage.NoEmptyTerminals()).ShouldBe("No terminal sessions without messages.");
    }

    [Fact]
    public void RefuseToRenameASessionWithoutMessages()
    {
        Wording.Describe(new StatusMessage.NoMessagesToRename(Listed.As("fix-123"))).ShouldBe("fix-123 has no messages yet, so it cannot be renamed; send it something first.");
    }

    [Fact]
    public void WaitForAWorkingSessionBeforeRenaming()
    {
        Wording.Describe(new StatusMessage.WorkingSoRenameWaits(Listed.As("fix-123"))).ShouldBe("fix-123 is working; wait until it is idle or needs input, because renaming restarts it.");
    }

    [Fact]
    public void SayARenameWasCancelled()
    {
        Wording.Describe(new StatusMessage.RenameCancelled()).ShouldBe("Rename cancelled.");
    }

    [Fact]
    public void SayANameIsRequired()
    {
        Wording.Describe(NameProblem.Missing).ShouldBe("A session name is required.");
        Wording.Describe(new StatusMessage.InvalidName(NameProblem.Missing)).ShouldBe("A session name is required.");
        Wording.Describe(new StatusMessage.InvalidAccountLabel(AccountLabelProblem.Blank)).ShouldBe("An account label cannot be blank.");
        Wording.Describe(new StatusMessage.InvalidAccountLabel(AccountLabelProblem.TooLong)).ShouldBe("An account label is at most 8 characters.");
        Wording.Describe(new StatusMessage.InvalidAccountLabel(AccountLabelProblem.ControlCharacter)).ShouldBe("An account label cannot hold a control character.");
        Wording.Describe(new StatusMessage.InvalidAccountLabel(AccountLabelProblem.Taken)).ShouldBe("Another account already uses that label.");
    }

    [Fact]
    public void SayABackgroundSessionIsAlreadyInTheBackground()
    {
        Wording.Describe(new StatusMessage.AlreadyInBackground(Listed.As("fix-123"))).ShouldBe("fix-123 already runs in the background.");
    }

    [Fact]
    public void WaitForAWorkingSessionBeforeAdopting()
    {
        Wording.Describe(new StatusMessage.WorkingSoAdoptWaits(Listed.As("fix-123"))).ShouldBe("fix-123 is working; wait until it is idle or needs input, so nothing in flight is lost.");
    }

    // The worktrees view.

    [Fact]
    public void SayNoWorktreeIsSelected()
    {
        Wording.Describe(new StatusMessage.NoWorktreeSelected()).ShouldBe("No worktree selected.");
    }

    [Fact]
    public void GiveTheReasonARemovalWasRefusedAndOfferTheForceKey()
    {
        Wording.Describe(new StatusMessage.NotRemoved(new RemovalReason.ChangesWouldBeLost(3), OfferForce: true))
            .ShouldBe("Not removed: 3 changed or untracked files would be lost. D forces after a typed confirmation.");
    }

    [Fact]
    public void GiveTheReasonARemovalWasRefusedWithoutTheForceKey()
    {
        Wording.Describe(new StatusMessage.NotRemoved(new RemovalReason.Locked(), OfferForce: false))
            .ShouldBe("Not removed: the worktree is locked.");
    }

    [Fact]
    public void SayAForceRemovalWasCancelled()
    {
        Wording.Describe(new StatusMessage.ForceCancelled()).ShouldBe("Cancelled; nothing removed.");
    }

    [Fact]
    public void SayNothingWasTypedForAForceRemoval()
    {
        Wording.Describe(new StatusMessage.NothingTyped()).ShouldBe("Nothing was typed; nothing removed.");
    }

    [Fact]
    public void ShowWhatWasTypedWhenItIsNotTheName()
    {
        Wording.Describe(new StatusMessage.TypedWrongName("x", "Northwind.Orders-fix-123")).ShouldBe("You typed x, not Northwind.Orders-fix-123; nothing removed.");
    }

    [Fact]
    public void SayThereIsNothingToPruneWithoutARepository()
    {
        Wording.Describe(new StatusMessage.NothingToPrune("Northwind.Orders")).ShouldBe("Nothing to prune: the repository Northwind.Orders no longer exists.");
    }

    [Fact]
    public void SayALeftoverFolderIsNotAWorktree()
    {
        Wording.Describe(new StatusMessage.LeftoverFolder("fix-service-tests")).ShouldBe("fix-service-tests is a leftover folder, not a worktree.");
    }

    [Fact]
    public void SayNoSessionRunsInTheWorktree()
    {
        Wording.Describe(new StatusMessage.NoSessionIn("Northwind.Orders-fix-123")).ShouldBe("No session is running in Northwind.Orders-fix-123.");
        Wording.Describe(new StatusMessage.SessionNotListed(Listed.As("fix-123"))).ShouldBe("fix-123 is not in the sessions list any more; it may have ended. Try again after the next refresh.");
    }

    [Fact]
    public void SayAStoppedSessionHasNothingToMeasure()
    {
        Wording.Describe(new StatusMessage.NothingToMeasure(Listed.As("fix-123"))).ShouldBe("fix-123 has no process to measure; it is stopped.");
        Wording.Working(new ShowMemory(Job, 5151)).ShouldBe("Measuring fix-123...");
    }

    [Fact]
    public void TitleTheMemoryDialogWithTheSessionName()
    {
        Wording.MemoryDialogTitle(Listed.As("fix-123")).ShouldBe("Memory: fix-123");
    }

    [Fact]
    public void LayOutTheMemoryBreakdownAsAlignedLines()
    {
        MemoryBreakdown breakdown = new(
            Listed.As("fix-123"),
            MemorySize.FromMegabytes(296),
            [new MemoryShare("@azure-devops/mcp", MemorySize.FromMegabytes(100)), new MemoryShare("pwsh", MemorySize.FromMegabytes(78)), new MemoryShare("mcp-grafana", MemorySize.FromMegabytes(30))],
            MemorySize.FromMegabytes(504),
            16);

        Wording.MemoryBreakdownLines(breakdown).ShouldBe("""
            Claude Code         296 MB
            @azure-devops/mcp   100 MB
            pwsh                 78 MB
            mcp-grafana          30 MB

            Total               504 MB in 16 processes
            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void LayOutAMemoryBreakdownOfOneProcess()
    {
        MemoryBreakdown alone = new(Listed.As("fix-123"), MemorySize.FromMegabytes(296), [], MemorySize.FromMegabytes(296), 1);

        Wording.MemoryBreakdownLines(alone).ShouldBe("Claude Code   296 MB\n\nTotal         296 MB in 1 process");
    }

    [Fact]
    public void SayAnActionIsStillRunning()
    {
        Wording.Describe(new StatusMessage.StillRunning(new OpenTabForSession(Job, new LiveTab.None()))).ShouldBe("Still running: Opening a tab for fix-123...");
    }

    [Fact]
    public void SayTheSizeTheWizardNeeds()
    {
        Wording.Describe(new StatusMessage.WizardTooSmall(NeededColumns: 80, NeededRows: 29, Columns: 70, Rows: 24)).ShouldBe("The new-session window needs at least 80 x 29; this terminal is 70 x 24.");
    }

    [Fact]
    public void SayNoSolutionWasFound()
    {
        Wording.Describe(new StatusMessage.NoSolution("Northwind.Orders-fix-123")).ShouldBe("No solution found in Northwind.Orders-fix-123 or its src folder.");
    }

    [Fact]
    public void SayThePullRequestCell()
    {
        DateTimeOffset at = new(2026, 10, 20, 9, 0, 0, TimeSpan.Zero);
        PullRequest gitHub = new(PullRequestHost.GitHub, 123, new Uri("https://github.com/northwind/Northwind.Orders/pull/123"), PullRequestState.Open, at, new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded());
        PullRequest azure = new(PullRequestHost.AzureDevOps, 4521, new Uri("https://dev.azure.com/northwind/Trading/_git/Northwind.Orders/pullrequest/4521"), PullRequestState.Draft, at, new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded());

        Wording.PullRequestCell(new PullRequestLookup.Found(gitHub)).ShouldBe("#123 open");
        Wording.PullRequestCell(new PullRequestLookup.Found(gitHub with { Number = 88, State = PullRequestState.Merged })).ShouldBe("#88 merged");
        Wording.PullRequestCell(new PullRequestLookup.Found(gitHub with { State = PullRequestState.Closed })).ShouldBe("#123 closed");
        Wording.PullRequestCell(new PullRequestLookup.Found(gitHub with { State = PullRequestState.Draft })).ShouldBe("#123 draft");
        Wording.PullRequestCell(new PullRequestLookup.Found(azure)).ShouldBe("!4521 draft");
        Wording.PullRequestCell(new PullRequestLookup.Found(azure with { Number = 4460, State = PullRequestState.Completed })).ShouldBe("!4460 completed");
        Wording.PullRequestCell(new PullRequestLookup.Found(azure with { State = PullRequestState.Active })).ShouldBe("!4521 active");
        Wording.PullRequestCell(new PullRequestLookup.Found(azure with { State = PullRequestState.Abandoned })).ShouldBe("!4521 abandoned");
        Enum.GetValues<PullRequestGap>().ShouldAllBe(gap => Wording.PullRequestCell(new PullRequestLookup.Missing(gap)) == string.Empty);
    }

    [Theory]
    [InlineData(PullRequestGap.NoBranch, null, "fix-123 has no branch, so it has no pull request.")]
    [InlineData(PullRequestGap.NoRemote, null, "fix-123's repository has no origin remote to look up pull requests on.")]
    [InlineData(PullRequestGap.UnknownHost, null, "fix-123's origin is on neither GitHub nor Azure DevOps, so its pull requests cannot be looked up.")]
    [InlineData(PullRequestGap.CliMissing, PullRequestHost.GitHub, "Install the GitHub CLI (gh) to see fix-123's pull request.")]
    [InlineData(PullRequestGap.CliMissing, PullRequestHost.AzureDevOps, "Install the Azure CLI (az) with the azure-devops extension to see fix-123's pull request.")]
    [InlineData(PullRequestGap.NotSignedIn, PullRequestHost.GitHub, "Sign in with gh auth login to see fix-123's pull request.")]
    [InlineData(PullRequestGap.NotSignedIn, PullRequestHost.AzureDevOps, "Sign in with az login to see fix-123's pull request.")]
    [InlineData(PullRequestGap.CliMissing, null, "Install the GitHub CLI (gh) or the Azure CLI (az) to see fix-123's pull request.")]
    [InlineData(PullRequestGap.NotSignedIn, null, "Sign in with gh auth login or az login to see fix-123's pull request.")]
    [InlineData(PullRequestGap.Looking, null, "Still looking up fix-123's pull request; try again in a moment.")]
    [InlineData(PullRequestGap.Failed, PullRequestHost.GitHub, "The GitHub CLI (gh) could not list fix-123's pull requests.")]
    [InlineData(PullRequestGap.Failed, null, "Could not look up fix-123's pull requests.")]
    [InlineData(PullRequestGap.NoPullRequest, PullRequestHost.AzureDevOps, "No pull request found for fix-123's branch.")]
    [InlineData(PullRequestGap.BranchNotGivenToAz, PullRequestHost.AzureDevOps, "fix-123's branch name holds a character the Azure CLI cannot be given, so it was not looked up.")]
    public void SayWhyThereIsNoPullRequest(PullRequestGap gap, PullRequestHost? host, string expected)
    {
        LookupHost lookupHost = host is PullRequestHost known ? new LookupHost.Known(known) : new LookupHost.NotRead();

        Wording.Describe(new StatusMessage.NoPullRequest("fix-123", gap, lookupHost)).ShouldBe(expected);
    }

    [Fact]
    public void SayAPullRequestIsOpening()
    {
        PullRequest azure = new(PullRequestHost.AzureDevOps, 4521, new Uri("https://dev.azure.com/northwind/Trading/_git/Northwind.Orders/pullrequest/4521"), PullRequestState.Active, DateTimeOffset.UnixEpoch, new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded());

        Wording.Working(new OpenPullRequest(azure)).ShouldBe("Opening !4521...");
    }
    // Dialogs and the screen.

    [Fact]
    public void SayItIsUpToDate()
    {
        Wording.Describe(new StatusMessage.UpToDate(ReleaseVersions.Version("0.22.0"), TimeSpan.Zero)).ShouldBe("0.22.0 is the newest release (checked just now).");
        Wording.Describe(new StatusMessage.UpToDate(ReleaseVersions.Version("0.22.0"), TimeSpan.FromSeconds(-5))).ShouldBe("0.22.0 is the newest release (checked just now).");
        Wording.Describe(new StatusMessage.UpToDate(ReleaseVersions.Version("0.22.0"), TimeSpan.FromMinutes(1))).ShouldBe("0.22.0 is the newest release (checked 1m ago).");
        Wording.Describe(new StatusMessage.UpToDate(ReleaseVersions.Version("0.22.0"), TimeSpan.FromMinutes(3.5))).ShouldBe("0.22.0 is the newest release (checked 3m ago).");
        Wording.Describe(new StatusMessage.ReleasesNotReached()).ShouldBe("GitHub could not be asked for a newer release; check the connection and press U again.");
        Wording.Describe(new StatusMessage.Working(new SelfUpdate())).ShouldBe("Asking GitHub for a newer release...");
    }

    [Fact]
    public void AnnounceANewlyFoundReleaseOnceWithTheKeyThatShowsWhatChanged()
    {
        Wording.Describe(new StatusMessage.NewerReleaseFound(ReleaseVersions.Version("0.21.0"))).ShouldBe("Version 0.21.0 is available: press U to see what changed.");
        Wording.ToneOf(new StatusMessage.NewerReleaseFound(ReleaseVersions.Version("0.21.0"))).ShouldBe(StatusTone.Notice);
    }

    [Fact]
    public void SayTheUpdateCheckIsOff()
    {
        Wording.Describe(new StatusMessage.UpdateCheckOff()).ShouldBe("The update check is off, or this is a development build; nothing to update to.");
    }

    [Fact]
    public void SayALocalBuildIsUpdatedByInstallLocal()
    {
        Wording.Describe(new StatusMessage.LocalBuild()).ShouldBe(@"This is a local build: rerun tools\install-local.ps1 to update it.");
    }

    [Fact]
    public void SayTheUpdateTabIsOpening()
    {
        Wording.Working(new StartUpdate(ReleaseVersions.Version("0.10.0"))).ShouldBe("Opening a tab to update to 0.10.0...");
    }

    [Fact]
    public void SayTheEmptyTabsWereKept()
    {
        Wording.Describe(new StatusMessage.Kept()).ShouldBe("Kept.");
    }

    [Fact]
    public void SayNoSessionNeedsInput()
    {
        Wording.Describe(new StatusMessage.NoSessionNeedsInput()).ShouldBe("No session needs input.");
    }

    [Fact]
    public void SayNothingWasChosenToResume()
    {
        Wording.Describe(new StatusMessage.NothingToResume()).ShouldBe("Nothing to resume.");
    }

    [Fact]
    public void NameAnEffectWithNoDialog()
    {
        Wording.Describe(new StatusMessage.NoDialogFor("OpenSettings")).ShouldBe("No dialog is defined for OpenSettings.");
    }

    [Fact]
    public void SayWhatARunningEffectIsDoing()
    {
        Wording.Describe(new StatusMessage.Working(new StopSession(Job))).ShouldBe("Stopping...");
    }

    [Theory]
    [InlineData(LaunchStage.Fetching, BeforeBranching.Fetch, "Starting fix-123: fetching origin/main (1 of 4)...")]
    [InlineData(LaunchStage.Pulling, BeforeBranching.Pull, "Starting fix-123: pulling origin/main (1 of 4)...")]
    [InlineData(LaunchStage.CreatingWorktree, BeforeBranching.Fetch, "Starting fix-123: creating the worktree (2 of 4)...")]
    [InlineData(LaunchStage.StartingClaude, BeforeBranching.Fetch, "Starting fix-123: starting Claude Code (3 of 4)...")]
    [InlineData(LaunchStage.OpeningTab, BeforeBranching.Fetch, "Starting fix-123: opening its tab (4 of 4)...")]
    public void SayALaunchStep(LaunchStage stage, BeforeBranching choice, string words)
    {
        LaunchSteps steps = LaunchSteps.ForNewWorktree(SessionName.From("fix-123"), RemoteBranch.From("origin/main"), choice);

        Wording.Describe(new StatusMessage.Launching(steps.Step(stage))).ShouldBe(words);
    }

    [Fact]
    public void SayWhatAHandlerDid()
    {
        Wording.Describe(new StatusMessage.Reported(new StopSessionOutcome.Stopped(Listed.As("fix-123"), TabClosed: false))).ShouldBe("Stopped fix-123.");
    }

    [Fact]
    public void SayTheBranchWasKeptAfterTheRemoval()
    {
        Wording.Describe(new StatusMessage.BranchKept(new DeleteSessionOutcome.BranchNotMerged(Listed.As("fix-123"), new BranchToConfirm(FolderPath.From(Sessions.Repository), BranchName.From("fix-123")), TabClosed: false, FolderLeft: false)))
            .ShouldBe("Deleted fix-123 and removed the worktree; branch fix-123 is not merged. Branch kept.");
    }

    [Fact]
    public void SayTheBranchWasDeletedAfterTheRemoval()
    {
        Wording.Describe(new StatusMessage.Followed(new DeleteSessionOutcome.BranchNotMerged(Listed.As("fix-123"), new BranchToConfirm(FolderPath.From(Sessions.Repository), BranchName.From("fix-123")), TabClosed: false, FolderLeft: false), new DeleteBranchOutcome()))
            .ShouldBe("Deleted fix-123 and removed the worktree; branch fix-123 is not merged. Branch deleted.");
    }

    [Fact]
    public void SayBackgroundWorkFailed()
    {
        Wording.Describe(new StatusMessage.Failed("git exited with 128")).ShouldBe("Failed: git exited with 128");
    }

    [Fact]
    public void AskForANewName()
    {
        Wording.RenamePrompt(Listed.As("fix-123")).ShouldBe("Rename fix-123.\nThe session restarts under the new name and keeps its conversation.");
    }

    [Fact]
    public void AskBeforeDeletingASession()
    {
        Wording.DeleteSessionQuestion(Listed.As("fix-123")).ShouldBe("Delete fix-123?\nIts worktree is removed only when nothing in it would be lost.");
    }

    [Fact]
    public void AskBeforeClosingOneEmptyTab()
    {
        Wording.CloseEmptyQuestion([Listed.As("fix-123")]).ShouldBe("Close the tab of fix-123?\nNone of them has been sent a message, so nothing is lost.");
    }

    [Fact]
    public void AskBeforeClosingSeveralEmptyTabs()
    {
        Wording.CloseEmptyQuestion([Listed.As("fix-123"), Listed.As("repos-f6")]).ShouldBe("Close 2 tabs: fix-123, repos-f6?\nNone of them has been sent a message, so nothing is lost.");
    }

    [Fact]
    public void AskBeforeDeletingAnUnmergedBranchCreatedHere()
    {
        Wording.DeleteBranchQuestion(new BranchToConfirm(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Inventory"), BranchName.From("fix-123")), createdHere: true).ShouldBe("Branch fix-123 in Northwind.Inventory is not merged.\nDelete it anyway? Its commits that are on no remote branch are lost.");
    }

    [Fact]
    public void AskBeforeDeletingABranchNotCreatedHere()
    {
        Wording.DeleteBranchQuestion(new BranchToConfirm(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Inventory"), BranchName.From("fix-123")), createdHere: false).ShouldBe("Cader did not create branch fix-123 in Northwind.Inventory.\nDelete it anyway? Its commits that are on no remote branch are lost.");
    }

    [Fact]
    public void GiveEveryKeyATip()
    {
        foreach (KeyHelp key in Wording.SessionsKeys.Concat(Wording.WorktreesKeys).Concat(Wording.ConfigKeys))
        {
            key.Tip.ShouldNotBeNullOrWhiteSpace($"{key.Key} has no tip");
            key.Tip.Length.ShouldBeLessThanOrEqualTo(80, $"{key.Key}'s tip is too long");
            key.Tip.ShouldNotBe(key.Line, $"{key.Key}'s tip only repeats the help line");
        }
    }

    [Fact]
    public void ListF5InEveryTabsHelpAndOnEveryBar()
    {
        foreach (IReadOnlyList<KeyHelp> keys in new[] { Wording.SessionsKeys, Wording.WorktreesKeys, Wording.ConfigKeys })
        {
            KeyHelp f5 = keys.Single(key => key.Press == Key.F5);

            $"{f5.HelpKey} {f5.Line}".ShouldBe("F5 refresh this tab now");
            f5.Tip.ShouldBe("Refresh this tab now, as its timer would; nothing starts while it is refreshing.");
            f5.Hint.ShouldBe("Refresh");
        }

        KeyBar[] bars = [Wording.ConfigBar(updateKnown: true), Wording.WorktreesBar(updateKnown: true), Wording.SessionsBar(SessionsViewState.Empty, updateKnown: true)];
        bars.ShouldAllBe(bar => bar.Second.Count(item => item.Press == Key.F5) == 1);
    }

    [Fact]
    public void FitEveryColumnMeaningOnItsLines()
    {
        foreach (ColumnHelp column in Wording.SessionsColumns.Concat(Wording.WorktreesColumns))
        {
            column.Meaning.Split('\n').ShouldAllBe(line => line.Length <= 100, $"{column.Name} has a line over 100 characters");
        }
    }

    [Fact]
    public void ReturnHintIsOneShortLine()
    {
        Wording.ReturnHint.ShouldBe("Ctrl+Z detaches; the session keeps running.");
        Wording.ReturnHint.Length.ShouldBeLessThanOrEqualTo(60);
    }

    [Fact]
    public void SayWhereToSupportIt()
    {
        Wording.SupportLine.ShouldBe("Buy me a slice of a Claude Max plan: https://buymeacoffee.com/simonvane");
    }

    [Fact]
    public void WarnBeforeAForcedRemoval()
    {
        Wording.ForceRemoveWarning.ShouldBe("This deletes the folder below and everything in it that is not committed and pushed.\nTo confirm, give its name:");
    }

    [Fact]
    public void TitleAndWarnTheForcedDeletionOfABranchRowAsABranchNotAFolder()
    {
        Wording.ForceTitle(Placement.Folder).ShouldBe(Wording.ForceRemoveTitle);
        Wording.ForceTitle(Placement.NoFolder).ShouldBe("Force delete branch");
        Wording.ForceWarning(ForcedRow(WorktreeHealthKind.Ok, new Head.OnBranch(BranchName.From("fix-123"))))
            .ShouldBe("A worktree of Northwind.Inventory, on branch fix-123.\n" + Wording.ForceRemoveWarning);
        Wording.ForceWarning(ForcedRow(WorktreeHealthKind.Branch, new Head.OnBranch(BranchName.From("spike-refunds"))))
            .ShouldBe("A local branch of Northwind.Inventory.\nThis deletes the local branch below and every commit on it that is on no remote branch.\nTo confirm, give its name:");
    }

    [Fact]
    public void NameTheRepositoryAloneForAForcedRemovalOnNoBranch()
    {
        Wording.ForceWarning(ForcedRow(WorktreeHealthKind.Ok, new Head.Detached())).ShouldBe("A worktree of Northwind.Inventory.\n" + Wording.ForceRemoveWarning);
    }

    [Fact]
    public void SayWhatEscKeepsInATypedConfirmation()
    {
        Wording.ForceHint(Placement.Folder).ShouldBe("Enter removes once the text matches exactly. Esc keeps the worktree.");
        Wording.ForceHint(Placement.NoFolder).ShouldBe("Enter deletes once the text matches exactly. Esc keeps the branch.");
    }

    private static WorktreeRow ForcedRow(WorktreeHealthKind health, Head head)
    {
        return new WorktreeRow(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Inventory"), FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Inventory-fix-123"), head, new WorktreeHealth(health, new HealthReason.None()), 0, 0, new LastCommit.Unknown(), new WorktreeSession.None(), 0, OwnerExists: true, FolderExists: true);
    }

    [Fact]
    public void AskBeforeDeletingABranchRowsBranch()
    {
        Wording.DeleteBranchRowQuestion(new BranchToConfirm(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Inventory"), BranchName.From("spike-refunds"))).ShouldBe("Delete the local branch spike-refunds in Northwind.Inventory?\nEvery commit on it is on a remote branch or inside its merged pull request.");
    }

    [Fact]
    public void SayARowWithNoFolderHasNoWorktree()
    {
        Wording.Describe(new StatusMessage.NoWorktree(BranchName.From("spike-refunds"))).ShouldBe("spike-refunds has no worktree; nothing to open or start there.");
    }

    [Fact]
    public void SayCaderNeverDeletesABranchOnOrigin()
    {
        Wording.Describe(new StatusMessage.NotDeletedOnOrigin(BranchName.From("c-new-bug"))).ShouldBe("c-new-bug is only on origin, and Cader never deletes a branch on origin.");
    }

    // What the status line says while an effect runs.

    [Fact]
    public void SayWhatEachSessionEffectIsDoingWhileItRuns()
    {
        Wording.Working(new OpenTabForSession(Job, new LiveTab.None())).ShouldBe("Opening a tab for fix-123...");
        Wording.Working(new StopSession(Job)).ShouldBe("Stopping...");
        Wording.Working(new AdoptSession(Terminal)).ShouldBe("Moving fix-123 into the background...");
        Wording.Working(new RenameSession(Job, SessionName.From("fix-124"))).ShouldBe("Renaming fix-123 to fix-124...");
        Wording.Working(new CloseEmptyTerminals([Terminal])).ShouldBe("Closing...");
        Wording.Working(new ResumeSessions([Job, Job])).ShouldBe("Resuming 2...");
        Wording.Working(new DeleteSession(Job)).ShouldBe("Deleting fix-123...");
        Wording.Working(new DeleteBranch(new BranchToConfirm(FolderPath.From(Sessions.Repository), BranchName.From("fix-123")))).ShouldBe("Deleting branch fix-123...");
    }

    [Fact]
    public void SayWhatEachWorktreeEffectIsDoingWhileItRuns()
    {
        Wording.Working(new RemoveWorktree(Worktree, Forced: false)).ShouldBe("Removing Northwind.Orders-fix-123...");
        Wording.Working(new PruneRepository(FolderPath.From(Worktrees.Repository))).ShouldBe("Pruning...");
        Wording.Working(new OpenShellTab(Worktree)).ShouldBe("Opening a shell in Northwind.Orders-fix-123...");
    }

    [Fact]
    public void SayWhichFileIsOpeningInTheEditor()
    {
        Wording.Working(new OpenFileInEditor(FolderPath.From(@"C:\Users\me\AppData\Local\Cader\config.json"))).ShouldBe("Opening config.json in the editor...");
    }

    [Fact]
    public void SayNoSettingIsSelected()
    {
        Wording.Describe(new StatusMessage.NoSettingSelected()).ShouldBe("No setting selected.");
    }

    [Fact]
    public void SayWhatEachFolderEffectIsDoingWhileItRuns()
    {
        FolderPath folder = FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-123");

        Wording.Working(new CopyFolderPath(folder)).ShouldBe("Copying...");
        Wording.Working(new OpenFolderInEditor(folder)).ShouldBe("Opening Northwind.Orders-fix-123 in the editor...");
        Wording.Working(new FindSolution(folder, "Northwind.Orders")).ShouldBe("Looking for a solution in Northwind.Orders-fix-123...");
        Wording.Working(new OpenSolution(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-123\Northwind.Orders.slnx")).ShouldBe("Opening Northwind.Orders.slnx...");
    }

    [Fact]
    public void AskWhichSolutionToOpen()
    {
        Wording.ChooseSolutionTitle.ShouldBe("Open solution");
        Wording.ChooseSolutionQuestion("Northwind.Orders-fix-123").ShouldBe("Northwind.Orders-fix-123 holds more than one solution. Which one?");
    }

    [Fact]
    public void NameTheSessionBeingStarted()
    {
        LaunchPlan plan = new(
            FolderPath.From(Sessions.Repository), SessionName.From("Fix flaky tests"), new LaunchPlace.CurrentBranch(),
            WorktreeBase.RemoteDefault, new OpeningPrompt.None(), new RepositoryChoice("Northwind.Orders", FolderPath.From(Sessions.Repository), IsRepository: true), BeforeBranching.Fetch);

        Wording.Working(new StartSession(plan)).ShouldBe("Starting Fix flaky tests...");
    }

    [Fact]
    public void FallBackToAPlainWordForAnyOtherEffect()
    {
        Wording.Working(new Quit()).ShouldBe("Working...");
    }

    // Why a worktree cannot be removed, and what is wrong with it.

    public static TheoryData<Type> RemovalReasons => [.. typeof(RemovalReason).GetNestedTypes().Where(type => type.IsAssignableTo(typeof(RemovalReason)))];

    [Theory]
    [MemberData(nameof(RemovalReasons))]
    public void HaveWordsForEveryRemovalReason(Type type)
    {
        RemovalReason reason = (RemovalReason)Fixtures.Build(type);

        Wording.Describe(reason).ShouldNotBe(reason.ToString(), $"{type.Name} has no arm in Wording.Describe");
    }

    [Fact]
    public void NameTheSessionUsingTheWorktree()
    {
        Wording.Describe(new RemovalReason.LiveSession(Listed.As("fix-123"))).ShouldBe("session fix-123 is using it");
    }

    [Fact]
    public void SayTheWorktreeIsLocked()
    {
        Wording.Describe(new RemovalReason.Locked()).ShouldBe("the worktree is locked");
    }

    [Fact]
    public void CountTheLeftoverFilesThatWouldBeLost()
    {
        Wording.Describe(new RemovalReason.LeftoverFilesWouldBeLost(12, AtLeast: false)).ShouldBe("12 files that git no longer tracks would be lost");
    }

    [Fact]
    public void SayAtLeastWhenTheLeftoverFilesWereCountedUpToALimit()
    {
        Wording.Describe(new RemovalReason.LeftoverFilesWouldBeLost(1000, AtLeast: true)).ShouldBe("at least 1000 files that git no longer tracks would be lost");
    }

    [Fact]
    public void CountTheChangesThatWouldBeLost()
    {
        Wording.Describe(new RemovalReason.ChangesWouldBeLost(3)).ShouldBe("3 changed or untracked files would be lost");
    }

    [Fact]
    public void CountTheUnpushedCommitsOnTheBranch()
    {
        Wording.Describe(new RemovalReason.UnpushedCommits("fix-123", 2)).ShouldBe("branch fix-123 has 2 unpushed commits");
    }

    [Fact]
    public void SayAWorktreeOfARepositoryOutsideTheRootsIsNotRemoved()
    {
        Wording.Describe(new RemovalReason.RepositoryOutsideRoots()).ShouldBe("its repository is not under the roots; add that root in settings or remove the worktree with git there");
    }

    [Fact]
    public void SayALeftoverOutsideTheRootsIsNotDeleted()
    {
        Wording.Describe(new RemovalReason.OutsideTheRoots(FolderPath.From(@"D:\Northwind.Archive"))).ShouldBe(@"D:\Northwind.Archive is outside the repository roots and the worktree root, so it is not deleted");
    }

    [Fact]
    public void SayARepositoryThatHasGoneCanBeRemovedFromTheWorktreesTab()
    {
        Wording.Describe(new RemovalReason.RepositoryGone(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders")))
            .ShouldBe(@"its repository C:\Users\me\source\repos\Northwind.Orders no longer exists; remove it from the Worktrees tab");
    }

    [Fact]
    public void SayGitCouldNotInspectTheWorktree()
    {
        Wording.Describe(new RemovalReason.GitFailed("fatal: not a git repository"))
            .ShouldBe("git could not inspect it: fatal: not a git repository; check it on the Worktrees tab");
    }

    public static TheoryData<Type> HealthReasons => [.. typeof(HealthReason).GetNestedTypes().Where(type => type.IsAssignableTo(typeof(HealthReason)))];

    [Theory]
    [MemberData(nameof(HealthReasons))]
    public void HaveWordsForEveryHealthReason(Type type)
    {
        HealthReason reason = (HealthReason)Fixtures.Build(type);

        Wording.Describe(reason).ShouldNotBe(reason.ToString(), $"{type.Name} has no arm in Wording.Describe");
    }

    [Fact]
    public void SayNothingForAHealthyWorktree()
    {
        Wording.Describe(new HealthReason.None()).ShouldBeEmpty();
    }

    [Fact]
    public void SayTheFolderIsGone()
    {
        Wording.Describe(new HealthReason.FolderGone()).ShouldBe("registered with git but the folder is gone");
    }

    [Fact]
    public void SayTheGitFileIsGone()
    {
        Wording.Describe(new HealthReason.GitFileGone()).ShouldBe("registered with git but its .git file is gone");
    }

    [Fact]
    public void GiveGitsOwnWordsForALock()
    {
        Wording.Describe(new HealthReason.Locked("in use by another tool")).ShouldBe("in use by another tool");
    }

    [Fact]
    public void SayTheRegistrationIsGone()
    {
        Wording.Describe(new HealthReason.RegistrationGone()).ShouldBe("its .git file points at a registration that no longer exists");
    }

    [Fact]
    public void SayAFolderUnderClaudeWorktreesIsNoLongerListed()
    {
        Wording.Describe(new HealthReason.UnderClaudeWorktrees()).ShouldBe(@"under .claude\worktrees but git no longer lists it");
    }

    [Fact]
    public void SayALeftoverFolderIsEmpty()
    {
        Wording.Describe(new HealthReason.EmptyLeftover()).ShouldBe("leftover folder with nothing in it");
    }

    [Fact]
    public void SayAFolderIsNotRegistered()
    {
        Wording.Describe(new HealthReason.NotRegistered()).ShouldBe("folder is not registered with git");
    }

    [Fact]
    public void SayABranchIsCheckedOutInNoWorktree()
    {
        Wording.Describe(new HealthReason.CheckedOutNowhere()).ShouldBe("checked out in no worktree");
    }

    [Fact]
    public void SayABranchIsOnlyOnOriginAsOfTheLastFetch()
    {
        Wording.Describe(new HealthReason.OnlyOnOrigin()).ShouldBe("only on origin, as of the last fetch");
    }

    [Fact]
    public void NameTheRepositoryOfAWorktreeThatIsElsewhere()
    {
        Wording.Describe(new HealthReason.RepositoryOutsideRoots(FolderPath.From(@"D:\other\Northwind.Ledger"))).ShouldBe(@"its repository D:\other\Northwind.Ledger is not under the roots");
    }

    // The typed-confirmation dialog.

    [Fact]
    public void SayWhatToTypeWhenNothingIsTypedYet()
    {
        Wording.NothingTypedYet("Northwind.Orders-fix-123").ShouldBe("Nothing typed yet; the name to type is Northwind.Orders-fix-123.", "the same dialog asks for a branch row's branch");
    }

    [Fact]
    public void SayWhatWasTypedWhenItIsNotTheSame()
    {
        Wording.NotTheSame("Northwind.Orders").ShouldBe("Not the same: you typed Northwind.Orders.");
    }

    [Fact]
    public void SayTheNameWasCopiedToTheClipboard()
    {
        Wording.CopiedToClipboard("Northwind.Orders-fix-123").ShouldBe("Copied Northwind.Orders-fix-123 to the clipboard; Ctrl+V pastes it into the box.");
    }

    [Fact]
    public void SayTheClipboardIsNotAvailable()
    {
        Wording.ClipboardUnavailable.ShouldBe("The clipboard is not available here; Shift+drag selects text in Windows Terminal.");
    }

    // The new-session wizard.

    public static TheoryData<Type> WizardProblems => [.. typeof(WizardProblem).GetNestedTypes().Where(type => type.IsAssignableTo(typeof(WizardProblem)))];

    [Theory]
    [MemberData(nameof(WizardProblems))]
    public void HaveWordsForEveryWizardProblem(Type type)
    {
        WizardProblem problem = (WizardProblem)Fixtures.Build(type);

        Wording.Describe(problem).ShouldNotBe(problem.ToString(), $"{type.Name} has no arm in Wording.Describe");
    }

    [Fact]
    public void SayNothingWhenTheWizardHasNoProblem()
    {
        Wording.Describe(new WizardProblem.None()).ShouldBeEmpty();
    }

    [Fact]
    public void AskForARepositoryInTheWizard()
    {
        Wording.Describe(new WizardProblem.NoRepository()).ShouldBe("Choose a repository: type part of its name, then ↑↓.");
    }

    [Fact]
    public void GiveThePlanBuildersReasonInTheWizard()
    {
        Wording.Describe(new WizardProblem.Refused(new LaunchProblem.WorktreeNeedsLetters()))
            .ShouldBe("A worktree needs a name with some letters or digits in it.");
    }

    // The settings dialog.

    public static TheoryData<Type> SettingsProblems => [.. typeof(SettingsProblem).GetNestedTypes().Where(type => type.IsAssignableTo(typeof(SettingsProblem)))];

    [Theory]
    [MemberData(nameof(SettingsProblems))]
    public void HaveWordsForEverySettingsProblem(Type type)
    {
        SettingsProblem problem = (SettingsProblem)Fixtures.Build(type);

        Wording.Describe(problem).ShouldNotBe(problem.ToString(), $"{type.Name} has no arm in Wording.Describe");
    }

    [Fact]
    public void SaySettingsProblems()
    {
        Wording.Describe(new SettingsProblem.NoRoots()).ShouldBe(@"Give a repository root: a full path, such as C:\Users\me\source\repos.");
        Wording.Describe(new SettingsProblem.RootAlreadyListed(FolderPath.From(@"D:\work"))).ShouldBe(@"D:\work is already a repository root.");
        Wording.Describe(new SettingsProblem.RootNotFullPath("repos")).ShouldBe(@"The repository root repos is not a full path, such as C:\Users\me\source\repos.");
        Wording.Describe(new SettingsProblem.RootMissing(FolderPath.From(@"D:\nowhere"))).ShouldBe(@"D:\nowhere does not exist.");
        Wording.Describe(new SettingsProblem.WorktreeRootNotFullPath()).ShouldBe(@"The worktree root must be a full path, such as C:\Users\me\source\worktrees.");
        Wording.Describe(new SettingsProblem.NoExecutable()).ShouldBe("A custom editor needs an executable.");
        Wording.Describe(new SettingsProblem.ExecutableNotFullPath()).ShouldBe(@"A custom editor's executable must be a full path, such as C:\Tools\subl.exe, so it is never looked for in the folder the console was started from.");
        Wording.Describe(new SettingsProblem.BatchFileExecutable()).ShouldBe("A batch file cannot be used as the editor: cmd.exe would read the folder path as commands.");
        Wording.Describe(new SettingsProblem.NoFolderPlaceholder()).ShouldBe("A custom editor's arguments need {folder} where the folder goes.");
        Wording.Describe(new SettingsProblem.ExecutableMissing(@"C:\Tools\subl.exe")).ShouldBe(@"C:\Tools\subl.exe does not exist.");
        Wording.Describe(new SettingsProblem.RefreshIntervalNotWholeSeconds(RefreshedTab.Sessions)).ShouldBe("The interval is a whole number of seconds from 0 to 3600, where 0 turns the timer off.");
    }

    [Fact]
    public void SaySettingsAreBeingSaved()
    {
        Wording.Working(new SaveSettings(TestSettings.For(@"C:\Users\me\source\repos"))).ShouldBe("Saving settings...");
    }

    [Fact]
    public void NameEveryEditorPreset()
    {
        Enum.GetValues<EditorPreset>().Select(Wording.Describe).ShouldBe(["VS Code", "Visual Studio", "Rider", "Explorer", "Custom"]);
    }

    [Fact]
    public void MarkAPresetNotFoundOnceTheDialogHasLooked()
    {
        PresetSearch looked = new PresetSearch.Looked(new HashSet<EditorPreset> { EditorPreset.Rider, EditorPreset.Explorer, EditorPreset.Custom });

        Wording.Describe(EditorPreset.Rider, looked).ShouldBe("Rider (not found)");
        Wording.Describe(EditorPreset.VsCode, looked).ShouldBe("VS Code");
        Wording.Describe(EditorPreset.Explorer, looked).ShouldBe("Explorer", "Explorer is never looked for");
        Wording.Describe(EditorPreset.Custom, looked).ShouldBe("Custom", "Custom is never marked");
        Wording.Describe(EditorPreset.Rider, new PresetSearch.NotYetLooked()).ShouldBe("Rider");
    }

    [Fact]
    public void SayTheTabArrowsInEveryHelpAndNoSettingsKey()
    {
        foreach (string help in new[] { Wording.SessionsHelp(@"C:\Users\me\.local\bin\claude.exe"), Wording.WorktreesHelp, Wording.ConfigHelp })
        {
            help.ShouldContain("the tab to the right");
            help.ShouldNotContain("the Config tab");
            help.ShouldNotContain("edit roots, worktree root and editor");
        }
    }

    // Refusals on the launch path, in the wizard and cader here.
    public static TheoryData<Type> LaunchProblems => [.. typeof(LaunchProblem).GetNestedTypes().Where(type => type.IsAssignableTo(typeof(LaunchProblem)))];

    [Theory]
    [MemberData(nameof(LaunchProblems))]
    public void HaveWordsForEveryLaunchProblem(Type type)
    {
        LaunchProblem problem = (LaunchProblem)Fixtures.Build(type);

        Wording.Describe(problem).ShouldNotBe(problem.ToString(), $"{type.Name} has no arm in Wording.Describe");
    }

    // The wizard's problem label is one line, about 104 columns wide in a 120-column terminal.
    private const int ProblemLineWidth = 100;

    [Theory]
    [MemberData(nameof(WizardProblems))]
    [MemberData(nameof(LaunchProblems))]
    public void FitEveryWizardProblemOnItsOneLine(Type type)
    {
        object problem = Fixtures.Build(type);
        string sentence = problem is WizardProblem wizardProblem ? Wording.Describe(wizardProblem) : Wording.Describe((LaunchProblem)problem);

        sentence.Length.ShouldBeLessThanOrEqualTo(ProblemLineWidth, sentence);
    }

    [Fact]
    public void GiveTheNameSentenceForARefusedLaunchName()
    {
        Wording.Describe(new LaunchProblem.InvalidName(NameProblem.Missing)).ShouldBe("A session name is required.");
    }

    [Fact]
    public void SayAWorktreeNeedsLettersOrDigits()
    {
        Wording.Describe(new LaunchProblem.WorktreeNeedsLetters()).ShouldBe("A worktree needs a name with some letters or digits in it.");
    }

    [Fact]
    public void SayAnOpeningPromptCannotStartWithADash()
    {
        Wording.Describe(new LaunchProblem.PromptLooksLikeAnOption()).ShouldBe("A prompt cannot start with a dash: Claude Code would read it as options. Start with a word.");
    }

    [Fact]
    public void SayANameLooksLikeAnOption()
    {
        Wording.NameLooksLikeAnOption("--promt").ShouldBe("--promt looks like an option, not a session name. To use it as the name, put -- before it: cader here -- --promt");
    }

    [Fact]
    public void SayClaudeCodeWasNotFound()
    {
        Wording.ClaudeNotFound.ShouldBe("Claude Code was not found. Install it with irm https://claude.ai/install.ps1 | iex, or put claude.exe on the PATH.");
    }

    [Fact]
    public void SayClaudeCodeIsOnlyABatchFileAndNameIt()
    {
        Wording.ClaudeIsABatchFile(@"C:\Users\me\AppData\Roaming\npm\claude.cmd")
            .ShouldBe(@"Claude Code was found only as the batch file C:\Users\me\AppData\Roaming\npm\claude.cmd, which Cader does not run: cmd.exe would read session names and prompts as commands. Install the native build with irm https://claude.ai/install.ps1 | iex.");
    }

    [Fact]
    public void SayGitWasNotFound()
    {
        Wording.GitNotFound.ShouldBe("git was not found on the PATH. Install Git for Windows (winget install --id Git.Git --exact --source winget) and open a new terminal.");
    }

    [Fact]
    public void TitleTheWizardByWhereTheSessionStarts()
    {
        Wording.WizardTitle(Wizard(), Fixtures.Noon, TimeZoneInfo.Utc).ShouldBe("New session");
        Wording.WizardTitle(Wizard(FixedFolder), Fixtures.Noon, TimeZoneInfo.Utc).ShouldBe("New session in Northwind.Orders-fix-123");
    }

    [Fact]
    public void TitleTheWizardByTheDraftItShowsAndWhenItWasSaved()
    {
        TimeZoneInfo unitedKingdom = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
        DateTimeOffset now = new(2026, 12, 2, 18, 0, 0, TimeSpan.Zero);
        LaunchDraft today = Draft(@"C:\Users\me\source\repos\Northwind.Orders", new DateTimeOffset(2026, 12, 2, 17, 15, 0, TimeSpan.Zero));
        LaunchDraft earlier = Draft(@"C:\Users\me\source\repos\Northwind.Billing", new DateTimeOffset(2026, 12, 1, 9, 40, 0, TimeSpan.Zero));
        LaunchDraft summer = Draft(FixedFolder, new DateTimeOffset(2026, 7, 1, 8, 40, 0, TimeSpan.Zero));

        Wording.WizardTitle(Wizard() with { Drafts = new WizardDrafts([today], 0) }, now, unitedKingdom).ShouldBe("New session: draft for Northwind.Orders, saved 17:15 today");
        Wording.WizardTitle(Wizard() with { Drafts = new WizardDrafts([today, earlier, today], 1) }, now, unitedKingdom).ShouldBe("New session: draft 2 of 3 for Northwind.Billing, saved 1 December 2026 09:40");
        Wording.WizardTitle(Wizard(FixedFolder) with { Drafts = new WizardDrafts([summer], 0) }, now, unitedKingdom).ShouldBe("New session in Northwind.Orders-fix-123: draft saved 1 July 2026 09:40");
    }

    private static LaunchDraft Draft(string folder, DateTimeOffset savedAt) =>
        new(DraftId.New(), FolderPath.From(folder), FolderPath.From(folder), "fix-tests", string.Empty, string.Empty, LaunchMode.NewWorktree, WorktreeBase.RemoteDefault, BeforeBranching.None, savedAt);

    [Fact]
    public void CaptionTheChosenRepositoryOrTheFixedDirectory()
    {
        Wording.WizardChosenCaption(Wizard()).ShouldBe("Repository");
        Wording.WizardChosenCaption(Wizard(FixedFolder)).ShouldBe("Directory");
    }

    [Fact]
    public void NameTheChosenRepositoryOrSayNone()
    {
        Wording.WizardChosen(Wizard()).ShouldBe("(none)");
        Wording.WizardChosen(Wizard(FixedFolder)).ShouldBe("Northwind.Orders-fix-123");
    }

    [Fact]
    public void HintTheWizardsKeys()
    {
        Wording.WizardHint(Wizard()).ShouldBe("Type to filter, ↑↓ to choose, Enter confirms the repository   Enter or Tab next field   F5 start and open in tab   Esc cancel");
        Wording.WizardHint(Wizard(FixedFolder)).ShouldBe("Enter or F5 starts and opens in tab   Esc cancel");
    }

    // cader setup-terminal.

    private const string SetupUsage = "Usage: cader setup-terminal [--sound <wav>] [--session-sound <wav>] [--yes] [--remove]";

    [Fact]
    public void GiveTheSetupTerminalUsageLine()
    {
        Wording.SetupTerminalUsage.ShouldBe(SetupUsage);
    }

    public static TheoryData<Type> SetupProblems => [.. typeof(TerminalSetupProblem).GetNestedTypes().Where(type => type.IsAssignableTo(typeof(TerminalSetupProblem)))];

    [Theory]
    [MemberData(nameof(SetupProblems))]
    public void HaveWordsForEveryTerminalSetupProblem(Type type)
    {
        TerminalSetupProblem problem = (TerminalSetupProblem)Fixtures.Build(type);

        Wording.DescribeSetupProblem(problem).ShouldEndWith(SetupUsage);
        Wording.DescribeSetupProblem(problem).ShouldNotBe(problem.ToString());
    }

    [Fact]
    public void SayWhyTerminalSetupWillNotRun()
    {
        Wording.DescribeSetupProblem(new TerminalSetupProblem.RemoveWithSound()).ShouldBe($"--remove cannot be combined with --sound or --session-sound. {SetupUsage}");
        Wording.DescribeSetupProblem(new TerminalSetupProblem.SoundNotFound(@"C:\Users\me\missing.wav")).ShouldBe($@"The sound file C:\Users\me\missing.wav does not exist. {SetupUsage}");
        Wording.DescribeSetupProblem(new TerminalSetupProblem.SoundNotWav(@"C:\Windows\Media\notes.txt")).ShouldBe($@"The sound file C:\Windows\Media\notes.txt is not a .wav file. {SetupUsage}");
    }

    [Fact]
    public void ShowWhatTheProfilesWillBe()
    {
        TerminalProfiles profiles = new(@"C:\Users\me\.dotnet\tools\cader.exe", new BellSound.File(@"C:\Windows\Media\Windows Notify Messaging.wav"), new BellSound.TerminalDefault());

        Wording.TerminalSetupPlan(@"C:\Users\me\AppData\Local\Microsoft\Windows Terminal\Fragments\Cader\cader.json", profiles, terminalHidesAProfile: false).ShouldBe("""
            Two Windows Terminal profiles will be written to C:\Users\me\AppData\Local\Microsoft\Windows Terminal\Fragments\Cader\cader.json
            Your Windows Terminal settings file is not changed.
              Cader          runs C:\Users\me\.dotnet\tools\cader.exe; bell sound C:\Windows\Media\Windows Notify Messaging.wav
              Cader session  runs PowerShell; bell sound is Windows Terminal's own
            Both ring the bell and flash the window and the taskbar.
            """);
    }

    [Fact]
    public void LeaveOutThatTerminalsSettingsAreNotChangedWhenItHidesAProfile()
    {
        TerminalProfiles profiles = new(@"C:\Users\me\.dotnet\tools\cader.exe", new BellSound.TerminalDefault(), new BellSound.TerminalDefault());

        Wording.TerminalSetupPlan(@"C:\f\cader.json", profiles, terminalHidesAProfile: true).ShouldBe("""
            Two Windows Terminal profiles will be written to C:\f\cader.json
              Cader          runs C:\Users\me\.dotnet\tools\cader.exe; bell sound is Windows Terminal's own
              Cader session  runs PowerShell; bell sound is Windows Terminal's own
            Both ring the bell and flash the window and the taskbar.
            """);
    }

    [Fact]
    public void AskBeforeWritingTheProfiles()
    {
        Wording.WriteProfilesQuestion.ShouldBe("Write the Windows Terminal profiles? [y/N] ");
    }

    [Fact]
    public void SayWhatWasWrittenAndToRestart()
    {
        Wording.ProfilesWritten(@"C:\f\cader.json").ShouldBe(@"Wrote C:\f\cader.json. Restart Windows Terminal to see the Cader and Cader session profiles.");
    }

    [Fact]
    public void SayAMissingDefaultSoundIsLeftOut()
    {
        Wording.DefaultSoundMissing("Cader", @"C:\Windows\Media\Windows Notify Messaging.wav")
            .ShouldBe(@"C:\Windows\Media\Windows Notify Messaging.wav was not found, so the Cader profile uses Windows Terminal's own bell sound.");
    }

    [Fact]
    public void ShowTheClaudeSettingBeforeAskingForIt()
    {
        Wording.ClaudeBellPlan(@"C:\Users\me\.claude\settings.json", replacing: null).ShouldBe("""
            Claude Code can ring the terminal bell when a session finishes or needs permission.
            This sets "preferredNotifChannel": "terminal_bell" in C:\Users\me\.claude\settings.json and keeps every other setting.
            """);
        Wording.ClaudeBellPlan(@"C:\Users\me\.claude\settings.json", replacing: "iterm2").ShouldBe("""
            Claude Code can ring the terminal bell when a session finishes or needs permission.
            This replaces "preferredNotifChannel": "iterm2" with "terminal_bell" in C:\Users\me\.claude\settings.json and keeps every other setting.
            """);
        Wording.TurnOnClaudeBellQuestion.ShouldBe("Turn on Claude Code's terminal bell? [y/N] ");
    }

    [Fact]
    public void SayWhatBecameOfClaudesSetting()
    {
        Wording.ClaudeBellAlreadyOn.ShouldBe("Claude Code's terminal bell is already on.");
        Wording.ClaudeBellEnabled(@"C:\Users\me\.claude\settings.json").ShouldBe(@"Set preferredNotifChannel to terminal_bell in C:\Users\me\.claude\settings.json. It applies to sessions started from now on.");
        Wording.ClaudeSettingsUnreadable(@"C:\Users\me\.claude\settings.json", "bad json").ShouldBe(@"Could not read C:\Users\me\.claude\settings.json (bad json), so it was left alone.");
    }

    [Fact]
    public void ShowTheEntryForAProfileWindowsTerminalHidesBeforeAskingToAddIt()
    {
        Wording.HiddenProfilesPlan(TerminalSettingsFile, [TerminalProfiles.Entries[1]]).ShouldBe("""
            Windows Terminal is hiding the Cader session profile: it keeps a profile deleted from its settings hidden, however often the fragment is written.
            This adds an entry to the profile list in C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json and keeps everything else in the file as it is:
              { "guid": "{cdf8708d-a821-5c97-95d0-fea560807dea}", "hidden": false, "name": "Cader session", "source": "Cader" }
            """);
        Wording.ShowHiddenProfilesQuestion.ShouldBe("Show the hidden profiles again? [y/N] ");
    }

    [Fact]
    public void NameEachHiddenProfileAndShowEachEntry()
    {
        Wording.HiddenProfilesPlan(TerminalSettingsFile, TerminalProfiles.Entries).ShouldBe("""
            Windows Terminal is hiding the Cader and Cader session profiles: it keeps a profile deleted from its settings hidden, however often the fragment is written.
            This adds an entry for each to the profile list in C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json and keeps everything else in the file as it is:
              { "guid": "{3d7a06d2-710f-51d9-90c9-dacae2c3ab46}", "hidden": false, "name": "Cader", "source": "Cader" }
              { "guid": "{cdf8708d-a821-5c97-95d0-fea560807dea}", "hidden": false, "name": "Cader session", "source": "Cader" }
            """);
    }

    [Fact]
    public void SayTheHiddenProfilesShowOnceTerminalReadsTheFile()
    {
        Wording.HiddenProfilesShown(TerminalSettingsFile, TerminalSettingsFile + ".2026-11-15T09-30-15.cader.backup").ShouldBe(@"Added the entries to C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json. Windows Terminal shows the profiles again once it reads the file, with no restart. The file as it was is kept as C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json.2026-11-15T09-30-15.cader.backup.");
    }

    [Fact]
    public void SayTerminalsSettingsChangedWhileTheyWereWritten()
    {
        Wording.TerminalSettingsChanged(TerminalSettingsFile).ShouldBe(@"C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json changed while setup was writing it, most likely saved by Windows Terminal, so nothing was written. Run the command again.");
    }

    [Fact]
    public void GiveTheEntriesToAddByHandWhenTerminalsSettingsFileIsReadOnly()
    {
        Wording.TerminalSettingsReadOnly(TerminalSettingsFile, [TerminalProfiles.Entries[1]]).ShouldBe("""
            Could not add the entries: C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json is read-only, so nothing was written.
            Add each of these to its profile list by hand, or clear its read-only attribute and run the command again:
              { "guid": "{cdf8708d-a821-5c97-95d0-fea560807dea}", "hidden": false, "name": "Cader session", "source": "Cader" }
            """);
    }

    [Fact]
    public void SayTerminalsNewSettingsDidNotCheckOut()
    {
        Wording.TerminalSettingsNotVerified(TerminalSettingsFile).ShouldBe(@"C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json would not have held exactly the profile list it should once changed, so nothing was written. A file that names ""profiles"" twice does this.");
    }

    [Fact]
    public void GiveTheEntriesToAddByHandWhenTerminalsSettingsFileIsALink()
    {
        Wording.TerminalSettingsLinked(TerminalSettingsFile, [TerminalProfiles.Entries[1]]).ShouldBe("""
            Could not add the entries: C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json is a link, and writing it would replace the link with a file, so nothing was written.
            Add each of these to the profile list in the file it links to:
              { "guid": "{cdf8708d-a821-5c97-95d0-fea560807dea}", "hidden": false, "name": "Cader session", "source": "Cader" }
            """);
    }

    [Fact]
    public void SayTerminalsUnreadableSettingsWereLeftAlone()
    {
        Wording.TerminalSettingsUnreadable(TerminalSettingsFile, "bad json").ShouldBe(@"Could not read Windows Terminal's settings or state (bad json), so C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json was left alone.");
    }

    [Fact]
    public void NameTheEntriesSetupAddedAndShowEach()
    {
        Wording.EntriesToRemovePlan(TerminalSettingsFile, TerminalProfiles.Entries).ShouldBe("""
            C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json holds the entries setup added to show the Cader and Cader session profiles again.
            This takes them out of its profile list and keeps everything else in the file as it is:
              { "guid": "{3d7a06d2-710f-51d9-90c9-dacae2c3ab46}", "hidden": false, "name": "Cader", "source": "Cader" }
              { "guid": "{cdf8708d-a821-5c97-95d0-fea560807dea}", "hidden": false, "name": "Cader session", "source": "Cader" }
            """);
    }

    [Fact]
    public void NameTheOneEntrySetupAdded()
    {
        Wording.EntriesToRemovePlan(TerminalSettingsFile, [TerminalProfiles.Entries[1]]).ShouldBe("""
            C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json holds the entry setup added to show the Cader session profile again.
            This takes it out of its profile list and keeps everything else in the file as it is:
              { "guid": "{cdf8708d-a821-5c97-95d0-fea560807dea}", "hidden": false, "name": "Cader session", "source": "Cader" }
            """);
    }

    [Fact]
    public void AskToTakeTheEntriesOut()
    {
        Wording.RemoveEntriesQuestion.ShouldBe("Take them out? [y/N] ");
    }

    [Fact]
    public void SayTheEntriesWereTakenOutAndNameTheCopy()
    {
        Wording.EntriesRemoved(TerminalSettingsFile, TerminalSettingsFile + ".2026-11-15T09-30-15.cader.backup").ShouldBe(@"Took the entries out of C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json. The file as it was is kept as C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json.2026-11-15T09-30-15.cader.backup.");
    }

    [Fact]
    public void GiveTheEntriesToTakeOutByHandWhenTerminalsSettingsFileIsALink()
    {
        Wording.TerminalSettingsLinkedForRemoval(TerminalSettingsFile, [TerminalProfiles.Entries[1]]).ShouldBe("""
            Could not take the entries out: C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json is a link, and writing it would replace the link with a file, so nothing was written.
            Take each of these out of the profile list in the file it links to:
              { "guid": "{cdf8708d-a821-5c97-95d0-fea560807dea}", "hidden": false, "name": "Cader session", "source": "Cader" }
            """);
    }

    [Fact]
    public void GiveTheEntriesToTakeOutByHandWhenTerminalsSettingsFileIsReadOnly()
    {
        Wording.TerminalSettingsReadOnlyForRemoval(TerminalSettingsFile, [TerminalProfiles.Entries[1]]).ShouldBe("""
            Could not take the entries out: C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json is read-only, so nothing was written.
            Take each of these out of its profile list by hand, or clear its read-only attribute and run the command again:
              { "guid": "{cdf8708d-a821-5c97-95d0-fea560807dea}", "hidden": false, "name": "Cader session", "source": "Cader" }
            """);
    }

    private const string TerminalSettingsFile = @"C:\Users\me\AppData\Local\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json";

    [Fact]
    public void SayNothingWasWritten()
    {
        Wording.NothingWritten.ShouldBe("Nothing was written.");
    }

    [Fact]
    public void SayWhatRemovingDid()
    {
        Wording.ProfilesRemoved(@"C:\f\cader.json").ShouldBe(@"Removed C:\f\cader.json. Restart Windows Terminal to drop the profiles.");
        Wording.NothingToRemove.ShouldBe("There is nothing to remove.");
    }

    [Fact]
    public void ReportAFailedSetupWrite()
    {
        Wording.TerminalSetupFailed(@"C:\f\cader.json", "access denied").ShouldBe(@"Could not write C:\f\cader.json: access denied");
    }

    [Fact]
    public void SayWhereAProblemReportGoesBeforeItGoes()
    {
        Wording.ProblemReportDialogTitle.ShouldBe("Report a problem");
        Wording.ProblemReportExplanation.ShouldBe("Holds no names, paths or code. Opening the page passes the title and this text to GitHub in its address; nothing is public until you submit it there, where you describe the problem.");
        Wording.ProblemReportTitleCaption.ShouldBe("Title (blank for a default)");
        Wording.ProblemReportPreviewCaption.ShouldBe("Diagnostics the page will be filled in with");
        Wording.ProblemReportButtons.ShouldBe(["Open in browser", "Copy text", "Cancel"]);
    }

    [Fact]
    public async Task SayWhatTheProblemReportIsDoing()
    {
        ProblemReport report = await new ProblemReports(new DiagnosticLog(new FakeTimeProvider(Fixtures.Noon), []), new ProcessCounts(), new FakeCrashFile(), () => new Started(new ToolVersion("0.18.0"), null, new Version(10, 0), new Version(10, 0), 120, 36), TestSettings.Current(@"C:\Users\me\source\repos"), new FakeTimeProvider(Fixtures.Noon)).BuildAsync();

        Wording.Working(new ShowProblemReport()).ShouldBe("Gathering the diagnostics...");
        Wording.Working(new OpenProblemReport(ReportTitle.From("x"), report)).ShouldBe("Opening the problem report in your browser...");
        Wording.Working(new CopyProblemReport(ReportTitle.From("x"), report)).ShouldBe("Copying the problem report...");
    }

    [Fact]
    public void GiveABlankReportTitleTheVersion()
    {
        Wording.DefaultReportTitle(new ToolVersion("0.18.0")).ShouldBe("Problem report from Cader 0.18.0");
    }

    [Fact]
    public void SayWhyAReportTitleIsRefused()
    {
        Wording.Describe(ReportTitleProblem.TooLong).ShouldBe("A title can have at most 200 characters.");
        Wording.Describe(ReportTitleProblem.Missing).ShouldBe("Type a title.");
    }

    [Fact]
    public void PreviewWhatTheWizardsNameBecomes()
    {
        FolderPath root = FolderPath.From(@"C:\Users\me\source\worktrees");

        Wording.PreviewCurrentBranch("Northwind.Orders").ShouldBe("Runs in Northwind.Orders on its current branch; the name is only the session's label.");
        Wording.PreviewFolder(@"C:\repos").ShouldBe(@"Runs in C:\repos, which is not a repository, so Where does not apply.");
        Wording.PreviewBeforeAName("Northwind.Orders", root).ShouldBe(@"The name becomes the worktree folder Northwind.Orders-<name> under C:\Users\me\source\worktrees and its branch.");
        Wording.PreviewWorktree("Northwind.Orders-fix-123-flaky-tests", root, BranchName.From("fix-123-flaky-tests"))
            .ShouldBe(@"Worktree Northwind.Orders-fix-123-flaky-tests under C:\Users\me\source\worktrees, on branch fix-123-flaky-tests.");
    }

    [Fact]
    public void TitleTheTrustAndUpdateTabs()
    {
        Wording.TrustTabTitle("Northwind.Orders").ShouldBe("Trust Northwind.Orders");
        Wording.TrustTabMessage("Bob's tools").ShouldBe("Cader: accept the trust prompt for Bob's tools, then press n in Cader to retry.");
        Wording.DraftGone.ShouldBe("That launch draft is gone: it was started or discarded. Start the session from Cader's wizard.");
        Wording.TrustTabStartsTheDraft("Bob's tools", "fix-tests").ShouldBe("Cader: accept the trust prompt for Bob's tools, and fix-tests starts here with your prompt and description.");
        Wording.UpdateTabTitle.ShouldBe("Update Cader");
    }

    [Fact]
    public void HintWhatToDoWhenTheUpgradeFails()
    {
        Wording.WingetUpdateFailedHint.ShouldBe("Cader: the upgrade failed. If winget says a file is in use, quit every Cader that is still open; if it found no newer package, winget may not have this release yet. Then press U in Cader again.");
    }

    [Fact]
    public void HintWhatToDoWhenTheInstallScriptFails()
    {
        Wording.ScriptUpdateFailedHint.ShouldBe("Cader: the update failed. If it says Cader is running, quit every Cader that is still open, then press U in Cader again, or run the install command from the README.");
    }

    [Fact]
    public void AskBeforeQuittingWhileAnActionRuns()
    {
        Wording.QuitWhileRunningTitle.ShouldBe("Quit");
        Wording.QuitWhileRunningQuestion.ShouldBe("An action is still running; quit anyway?");
        Wording.QuitWhileRunningButtons.ShouldBe(["Quit", "Keep open"]);
    }

    [Fact]
    public void NameEveryDialogAndItsButtons()
    {
        Wording.KeysTitle.ShouldBe("Keys");
        Wording.DeleteBranchTitle.ShouldBe("Delete branch");
        Wording.DeleteBranchButtons.ShouldBe(["Delete branch", "Keep"]);
        Wording.RenameTitle.ShouldBe("Rename session");
        Wording.CloseEmptyTitle.ShouldBe("Close empty terminal sessions");
        Wording.CloseEmptyButtons.ShouldBe(["Close", "Keep"]);
        Wording.ForceRemoveTitle.ShouldBe("Force remove");
        Wording.DeleteSessionTitle.ShouldBe("Delete session");
        Wording.DeleteButtons.ShouldBe(["Delete", "Cancel"]);
        Wording.CancelButton.ShouldBe("_Cancel");
        Wording.CancelWithEscButton.ShouldBe("_Cancel (Esc)");
        Wording.CopyNameButton.ShouldBe("Cop_y name (F2)");
        Wording.StartButton.ShouldBe("_Start (F5)");
        Wording.NextDraftButton.ShouldBe("Next draft (F6)");
        Wording.DiscardDraftButton.ShouldBe("Discard draft (F8)");
        Wording.SaveButton.ShouldBe("_Save (F5)");
    }

    [Fact]
    public void AskToDeleteEachLogFileThereWithItsSize()
    {
        LogFiles both = new FakeDiagnosticLogFiles().WithCurrent(2_516_582).WithOlder(10_485_700).Read();

        Wording.ClearLogTitle.ShouldBe("Clear diagnostic log");
        Wording.ClearLogQuestion(both).ShouldBe("Delete cader.log (2.4 MB) and cader.log.1 (10.0 MB)?\nThe events kept for a problem report stay. While Diagnostic log is on, a new cader.log starts with its next event.");
    }

    [Fact]
    public void NeverNameALogFileThatIsNotThere()
    {
        Wording.ClearLogQuestion(new FakeDiagnosticLogFiles().WithCurrent(2_516_582).Read()).ShouldStartWith("Delete cader.log (2.4 MB)?\n");
        Wording.ClearLogQuestion(new FakeDiagnosticLogFiles().WithOlder(10_485_700).Read()).ShouldStartWith("Delete cader.log.1 (10.0 MB)?\n");
        Wording.ClearLogQuestion(new FakeDiagnosticLogFiles().WithCurrent(2_516_582).Read()).ShouldNotContain("cader.log.1");
    }

    /// <summary>A wizard with no repositories to offer.</summary>
    private static WizardState Wizard() => Wizard(new WizardOrigin.Anywhere());

    /// <summary>A wizard fixed in one folder.</summary>
    private static WizardState Wizard(string fixedDirectory) => Wizard(WizardOrigin.In(FolderPath.From(fixedDirectory)));

    private static WizardState Wizard(WizardOrigin origin)
    {
        FakeFolders folders = new();

        return WizardState.Open(new RepositoryCatalogue(folders, TestSettings.Current()), [], [], folders, TestSettings.For(), origin);
    }
}