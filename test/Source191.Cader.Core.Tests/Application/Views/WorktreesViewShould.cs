using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Views;

public sealed class WorktreesViewShould
{
    private const string Repository = @"C:\repos\Northwind.Orders";

    private static readonly WorktreeRow Clean = Row(@"C:\repos\Northwind.Orders-fix-1", On("fix-1"), WorktreeHealthKind.Ok);
    private static readonly WorktreeRow Dirty = Row(@"C:\repos\Northwind.Orders-fix-2", On("fix-2"), WorktreeHealthKind.Ok) with { DirtyFiles = 5, UnpushedCommits = 2 };
    private static readonly WorktreeRow Locked = Row(@"C:\repos\Northwind.Orders-locked", On("maintenance"), WorktreeHealthKind.Locked, new HealthReason.Locked("another tool is using it"));
    private static readonly WorktreeRow Orphan = Row(@"C:\repos\Northwind.Orders\.claude\worktrees\fix-service-tests", new Head.Unknown(), WorktreeHealthKind.Orphan) with { LeftoverFileCount = 12 };
    private static readonly WorktreeRow Empty = Row(@"C:\code\Northwind.Orders.worktrees", new Head.Unknown(), WorktreeHealthKind.Empty) with { Repository = FolderPath.From(@"C:\code") };
    private static readonly WorktreeRow Gone = Row(@"C:\repos\Northwind.Retired-republish", new Head.Unknown(), WorktreeHealthKind.Broken) with { Repository = FolderPath.From(@"C:\repos\Northwind.Retired"), OwnerExists = false };
    private static readonly WorktreeRow Busy = Row(@"C:\repos\Northwind.Orders-fix-3", On("fix-3"), WorktreeHealthKind.Ok) with { Session = new WorktreeSession.Running(SessionId.From("sess-fix-3"), Listed.As("fix-the-tests")) };
    private static readonly WorktreeRow Elsewhere = Row(@"C:\Users\me\source\worktrees\Northwind.Ledger-fix", On("fix"), WorktreeHealthKind.Elsewhere, new HealthReason.RepositoryOutsideRoots(FolderPath.From(@"D:\other\Northwind.Ledger"))) with { Repository = FolderPath.From(@"D:\other\Northwind.Ledger"), DirtyFiles = 3 };

    private static readonly TitleCount NoBranches = new(0, "branch", "branches");

    private static readonly WorktreesViewState Loaded = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([Gone, Busy, Empty, Orphan, Locked, Dirty, Clean]));

    [Fact]
    public void RefreshTheTabOnF5()
    {
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.F5)).Effects.ShouldBe([new RefreshShownTab()]);
    }

    [Fact]
    public void RefreshTheTabOnF5WhileAFilterIsBeingTyped()
    {
        WorktreesViewState typing = Press(Loaded, Key.Slash, Key.Of('f'), Key.Of('i'), Key.Of('x'));

        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(typing, new KeyPressed(Key.F5));

        update.Effects.ShouldBe([new RefreshShownTab()]);
        update.State.List.Filter.Text.ShouldBe("fix");
        update.State.List.FilterEditing.ShouldBeTrue();
    }

    [Fact]
    public void ChooseATabWithTheTabKeys()
    {
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('2'))).Effects.OfType<SelectTab>().ShouldBeEmpty();
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Left)).Effects.ShouldBe([new PreviousTab()]);
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Right)).Effects.ShouldBe([new NextTab()]);
    }

    [Fact]
    public void OrderRowsByRepositoryNameThenPathAndSelectTheFirst()
    {
        Loaded.VisibleRows.Select(row => row.FolderName).ShouldBe(["Northwind.Orders.worktrees", "fix-service-tests", "Northwind.Orders-fix-1", "Northwind.Orders-fix-2", "Northwind.Orders-fix-3", "Northwind.Orders-locked", "Northwind.Retired-republish"]);
        Loaded.Selected.ShouldBe(Empty);
        Loaded.Title.ShouldBe(new TableTitle("worktree", Shown: 7, Total: 7, Filter: string.Empty, Selected: "Northwind.Orders.worktrees") with { Apart = NoBranches });
    }

    [Fact]
    public void GroupRowsByRepositoryNameAcrossRoots()
    {
        WorktreeRow zeta = Row(@"C:\Users\me\source\worktrees\Northwind.Zeta-fix", On("fix"), WorktreeHealthKind.Ok) with { Repository = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Zeta") };
        WorktreeRow alpha = Row(@"D:\work\Northwind.Alpha-fix", On("fix"), WorktreeHealthKind.Ok) with { Repository = FolderPath.From(@"D:\work\Northwind.Alpha") };
        WorktreeRow lowerCase = Row(@"D:\work\cader-tidy", On("tidy"), WorktreeHealthKind.Ok) with { Repository = FolderPath.From(@"D:\work\cader") };

        WorktreesViewState loaded = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([zeta, alpha, lowerCase]));

        loaded.VisibleRows.ShouldBe([lowerCase, alpha, zeta]);
    }

    /// <summary>Two clones of one repository in different roots stay apart, the one whose path sorts first above.</summary>
    [Fact]
    public void KeepTwoRepositoriesOfOneNameApartInTheOrderOfTheirPaths()
    {
        WorktreeRow onD = Row(@"D:\work\Northwind.Orders-a", On("a"), WorktreeHealthKind.Ok) with { Repository = FolderPath.From(@"D:\work\Northwind.Orders") };
        WorktreeRow onC = Row(@"C:\Users\me\source\repos\Northwind.Orders-b", On("b"), WorktreeHealthKind.Ok) with { Repository = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders") };
        WorktreeRow alsoOnD = Row(@"D:\work\Northwind.Orders-c", On("c"), WorktreeHealthKind.Ok) with { Repository = FolderPath.From(@"D:\work\Northwind.Orders") };

        WorktreesViewState loaded = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([onD, onC, alsoOnD]));

        loaded.VisibleRows.ShouldBe([onC, onD, alsoOnD]);
    }

    [Fact]
    public void PutAHeadingBeforeEachRepositorysRows()
    {
        Loaded.Lines.OfType<TableLine<WorktreeRow>.Heading>().Select(heading => heading.First).ShouldBe([Empty, Orphan, Gone]);
        Loaded.Lines.Count.ShouldBe(Loaded.VisibleRows.Count + 3);
        Loaded.Lines[1].ShouldBe(new TableLine<WorktreeRow>.Row(Empty));
    }

    [Fact]
    public void KeepFoldersBeforeBranchesWithinAGroup()
    {
        WorktreeRow spike = BranchRow("spike-refunds");
        WorktreeRow invoice = Row(@"C:\repos\Northwind.Billing-invoice-pdf", On("invoice-pdf"), WorktreeHealthKind.Ok) with { Repository = FolderPath.From(@"C:\repos\Northwind.Billing") };

        WorktreesViewState loaded = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([spike, Clean, invoice]));

        loaded.VisibleRows.ShouldBe([invoice, Clean, spike]);
    }

    [Fact]
    public void MoveTheSelectionWithTheArrowKeysAndStopAtTheEnds()
    {
        Press(Loaded, Key.Down, Key.Down).Selected.ShouldBe(Clean);
        Press(Loaded, Key.Up).Selected.ShouldBe(Empty);
        Press(Loaded, [.. Enumerable.Repeat(Key.Down, 10)]).Selected.ShouldBe(Gone);
    }

    [Fact]
    public void KeepTheSelectionAcrossARefreshAndFallBackToTheNearestRow()
    {
        WorktreesViewState onDirty = Press(Loaded, Key.Down, Key.Down, Key.Down);

        Reduce(onDirty, new WorktreeRowsLoaded([Clean, Dirty, Locked])).Selected.ShouldBe(Dirty);
        Reduce(onDirty, new WorktreeRowsLoaded([Clean, Locked])).Selected.ShouldBe(Locked);
        Reduce(onDirty, new WorktreeRowsLoaded([])).Selected.ShouldBeNull();
    }

    [Fact]
    public void ListARepositorysBranchRowsAfterItsWorktreesSoTheTabOpensOnAWorktree()
    {
        WorktreeRow spike = BranchRow("spike-refunds");
        WorktreeRow origin = OriginRow("c-new-bug");

        WorktreesViewState loaded = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([spike, origin, Dirty, Clean]));

        loaded.VisibleRows.ShouldBe([Clean, Dirty, origin, spike]);
        loaded.Selected.ShouldBe(Clean);
    }

    [Fact]
    public void NameTheBranchWhenARowWithNoFolderHasNoPullRequest()
    {
        WorktreeRow spike = BranchRow("spike-refunds") with { PullRequest = new PullRequestLookup.Missing(PullRequestGap.NoPullRequest) };

        WorktreesView.Reduce(Only(spike), new KeyPressed(Key.Of('p'))).State.Message.ShouldBe(new StatusMessage.NoPullRequest("spike-refunds", PullRequestGap.NoPullRequest, new LookupHost.NotRead()));
    }

    [Fact]
    public void CountWorktreesAndBranchesApartAndNameASelectedBranchRowByItsBranch()
    {
        WorktreesViewState loaded = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([Clean, Dirty, BranchRow("spike-refunds"), BranchRow("old-idea"), OriginRow("c-new-bug")]));

        Wording.Describe(loaded.Title).ShouldBe("2 worktrees, 3 branches, selected: Northwind.Orders-fix-1");
        Wording.Describe(Press(loaded, Key.Down, Key.Down, Key.Down, Key.Down).Title).ShouldBe("2 worktrees, 3 branches, selected: spike-refunds");
    }

    [Fact]
    public void LeaveOutACountOfNone()
    {
        WorktreesViewState branches = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([BranchRow("spike-refunds"), BranchRow("old-idea")]));

        Wording.Describe(branches.Title).ShouldBe("2 branches, selected: old-idea");
        Wording.Describe(Loaded.Title).ShouldBe("7 worktrees, selected: Northwind.Orders.worktrees");
        Wording.Describe(WorktreesViewState.Empty.Title).ShouldBe("0 worktrees");
    }

    [Fact]
    public void CountWorktreesAndBranchesApartUnderAFilter()
    {
        WorktreesViewState loaded = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([Clean, Dirty, BranchRow("spike-refunds"), BranchRow("old-idea"), OriginRow("c-new-bug")]));

        WorktreesViewState filtered = Press(loaded, Key.Slash, Key.Of('s'), Key.Of('p'), Key.Of('i'), Key.Of('k'), Key.Enter);

        Wording.Describe(filtered.Title).ShouldBe("1 of 2 worktrees, 3 branches match \"spik\", selected: spike-refunds");
    }
    [Fact]
    public void KeepTheSelectionOnOneOfTwoBranchRowsOfARepositoryAcrossAReload()
    {
        WorktreeRow spike = BranchRow("spike-refunds");
        WorktreeRow oldIdea = BranchRow("old-idea");
        WorktreesViewState loaded = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([spike, oldIdea]));

        WorktreesViewState moved = Press(loaded, Key.Down);

        moved.Selected.ShouldNotBe(loaded.Selected);
        Reduce(moved, new WorktreeRowsLoaded([oldIdea, spike])).Selected.ShouldBe(moved.Selected);
        Reduce(moved, new WorktreeRowsLoaded([spike, oldIdea])).Selected.ShouldBe(moved.Selected);
    }

    [Fact]
    public void FilterByABranchAndFindNoneInADetachedRow()
    {
        WorktreeRow detached = Row(@"C:\repos\Northwind.Orders-spike", new Head.Detached(), WorktreeHealthKind.Ok);
        WorktreesViewState state = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([Locked, detached]));

        Press(state, Key.Slash, Key.Of('m'), Key.Of('a'), Key.Of('i'), Key.Of('n'), Key.Of('t'), Key.Enter).VisibleRows.ShouldBe([Locked]);
        Press(state, Key.Slash, Key.Of('d'), Key.Of('e'), Key.Of('t'), Key.Of('a'), Key.Of('c'), Key.Enter).VisibleRows.ShouldBeEmpty();
    }

    [Fact]
    public void FilterByRepositoryFolderBranchOrHealth()
    {
        WorktreesViewState filtered = Press(Loaded, Key.Slash, Key.Of('o'), Key.Of('r'), Key.Of('p'), Key.Enter);

        filtered.VisibleRows.ShouldBe([Orphan]);
        filtered.Title.ShouldBe(new TableTitle("worktree", Shown: 1, Total: 7, Filter: "orp", Selected: "fix-service-tests") with { Apart = NoBranches });
        Press(filtered, Key.Escape).VisibleRows.Count.ShouldBe(7);
    }

    [Fact]
    public void RemoveACleanWorktreeOnD()
    {
        WorktreesViewState onClean = Press(Loaded, Key.Down, Key.Down);

        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(onClean, new KeyPressed(Key.Of('d')));

        update.Effects.ShouldBe([new RemoveWorktree(Clean, Forced: false)]);
    }

    [Fact]
    public void RefuseToRemoveAWorktreeWithUnpushedWorkAndNameTheReason()
    {
        WorktreesViewState onDirty = Press(Loaded, Key.Down, Key.Down, Key.Down);

        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(onDirty, new KeyPressed(Key.Of('d')));

        update.Effects.ShouldBeEmpty();
        update.State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.ChangesWouldBeLost(5), OfferForce: true));
    }

    [Fact]
    public void AskForATypedConfirmationBeforeForcing()
    {
        WorktreesViewState onDirty = Press(Loaded, Key.Down, Key.Down, Key.Down);

        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(onDirty, new KeyPressed(Key.Of('D')));

        update.Effects.ShouldBe([new ConfirmForceRemove(Dirty, ConfirmationText: "Northwind.Orders-fix-2")]);
    }

    [Fact]
    public void NeverForceALockedWorktreeOrOneWithALiveSession()
    {
        WorktreesViewState onLocked = Press(Loaded, Key.Down, Key.Down, Key.Down, Key.Down, Key.Down);
        WorktreesViewState onBusy = Press(Loaded, Key.Down, Key.Down, Key.Down, Key.Down);

        WorktreesView.Reduce(onLocked, new KeyPressed(Key.Of('D'))).State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.Locked(), OfferForce: false));
        WorktreesView.Reduce(onBusy, new KeyPressed(Key.Of('D'))).State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.LiveSession(Listed.As("fix-the-tests")), OfferForce: false));
        WorktreesView.Reduce(onBusy, new KeyPressed(Key.Of('D'))).Effects.ShouldBeEmpty();
    }

    [Fact]
    public void NotSuggestForceWhenTheRefusalCannotBeForced()
    {
        WorktreesViewState onLocked = At(Locked);
        WorktreesViewState onBusy = At(Busy);

        WorktreesView.Reduce(onLocked, new KeyPressed(Key.Of('d'))).State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.Locked(), OfferForce: false));
        WorktreesView.Reduce(onBusy, new KeyPressed(Key.Of('d'))).State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.LiveSession(Listed.As("fix-the-tests")), OfferForce: false));
        WorktreesView.Reduce(At(Dirty), new KeyPressed(Key.Of('d'))).State.Message.ShouldBeOfType<StatusMessage.NotRemoved>().OfferForce.ShouldBeTrue();
    }

    [Fact]
    public void DeleteAnEmptyLeftoverWithoutConfirmationAndConfirmAnOrphanWithFilesByFolderName()
    {
        WorktreesViewState onOrphan = Press(Loaded, Key.Down);

        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('d'))).Effects.ShouldBe([new RemoveWorktree(Empty, Forced: false)]);
        WorktreesView.Reduce(onOrphan, new KeyPressed(Key.Of('d'))).State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.LeftoverFilesWouldBeLost(12, AtLeast: false), OfferForce: true));
        WorktreesView.Reduce(onOrphan, new KeyPressed(Key.Of('D'))).Effects.ShouldBe([new ConfirmForceRemove(Orphan, ConfirmationText: "fix-service-tests")]);
    }

    [Fact]
    public void ExplainAWorktreeWhoseGitFileIsGoneAndForceItOnlyByItsTypedName()
    {
        WorktreeRow gitFileGone = Row(@"C:\repos\Northwind.Orders-fix-4", On("fix-4"), WorktreeHealthKind.Broken, new HealthReason.GitFileGone()) with { LeftoverFileCount = 12 };
        WorktreesViewState onIt = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([gitFileGone]));

        WorktreesView.Reduce(onIt, new KeyPressed(Key.Of('d'))).State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.LeftoverFilesWouldBeLost(12, AtLeast: false), OfferForce: true));
        WorktreesView.Reduce(onIt, new KeyPressed(Key.Of('D'))).Effects.ShouldBe([new ConfirmForceRemove(gitFileGone, ConfirmationText: "Northwind.Orders-fix-4")]);
    }

    [Fact]
    public void PruneWithCapitalPUnlessTheRepositoryHasGone()
    {
        WorktreesViewState onGone = Press(Loaded, [.. Enumerable.Repeat(Key.Down, 6)]);

        WorktreesView.Reduce(Press(Loaded, Key.Down, Key.Down), new KeyPressed(Key.Of('P'))).Effects.ShouldBe([new PruneRepository(FolderPath.From(Repository))]);
        ViewUpdate<WorktreesViewState> refused = WorktreesView.Reduce(onGone, new KeyPressed(Key.Of('P')));
        refused.Effects.ShouldBeEmpty();
        refused.State.Message.ShouldBe(new StatusMessage.NothingToPrune("Northwind.Retired"));
    }

    [Fact]
    public void NotPruneWithLowerP()
    {
        WorktreesView.Reduce(Press(Loaded, Key.Down, Key.Down), new KeyPressed(Key.Of('p'))).Effects.ShouldNotContain(effect => effect is PruneRepository);
    }

    [Fact]
    public void OpenTheSelectedRowsPullRequest()
    {
        PullRequest open = new(PullRequestHost.GitHub, 123, new Uri("https://github.com/northwind/Northwind.Orders/pull/123"), PullRequestState.Open, DateTimeOffset.UnixEpoch, new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded());
        WorktreesViewState state = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([Clean with { PullRequest = new PullRequestLookup.Found(open) }]));

        WorktreesView.Reduce(state, new KeyPressed(Key.Of('p'))).Effects.ShouldBe([new OpenPullRequest(open)]);
    }

    [Fact]
    public void ExplainAMissingPullRequest()
    {
        WorktreesViewState state = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([Clean with { PullRequest = new PullRequestLookup.Missing(PullRequestGap.Looking) }]));

        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(state, new KeyPressed(Key.Of('p')));

        update.Effects.ShouldBeEmpty();
        update.State.Message.ShouldBe(new StatusMessage.NoPullRequest("Northwind.Orders-fix-1", PullRequestGap.Looking, new LookupHost.NotRead()));
    }

    [Fact]
    public void NeedASelectionToOpenAPullRequest()
    {
        WorktreesView.Reduce(WorktreesViewState.Empty, new KeyPressed(Key.Of('p'))).State.Message.ShouldBe(new StatusMessage.NoWorktreeSelected());
    }

    [Fact]
    public void StartASessionOrAShellInARealWorktreeOnly()
    {
        WorktreesViewState onClean = Press(Loaded, Key.Down, Key.Down);

        WorktreesView.Reduce(onClean, new KeyPressed(Key.Of('n'))).Effects.ShouldBe([new StartSessionIn(Clean)]);
        WorktreesView.Reduce(onClean, new KeyPressed(Key.Of('o'))).Effects.ShouldBe([new OpenShellTab(Clean)]);
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('n'))).State.Message.ShouldBe(new StatusMessage.LeftoverFolder("Northwind.Orders.worktrees"));
    }

    [Fact]
    public void TreatAnElsewhereWorktreeAsRealForSessionsAndShells()
    {
        WorktreesViewState onElsewhere = At(Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([Clean, Elsewhere])), Elsewhere);

        WorktreesView.Reduce(onElsewhere, new KeyPressed(Key.Of('n'))).Effects.ShouldBe([new StartSessionIn(Elsewhere)]);
        WorktreesView.Reduce(onElsewhere, new KeyPressed(Key.Of('o'))).Effects.ShouldBe([new OpenShellTab(Elsewhere)]);
    }

    [Fact]
    public void NeverRemoveAnElsewhereWorktreeNorOfferForce()
    {
        WorktreesViewState onElsewhere = At(Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([Clean, Elsewhere])), Elsewhere);

        WorktreesView.Reduce(onElsewhere, new KeyPressed(Key.Of('d'))).State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.RepositoryOutsideRoots(), OfferForce: false));
        WorktreesView.Reduce(onElsewhere, new KeyPressed(Key.Of('D'))).State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.RepositoryOutsideRoots(), OfferForce: false));
        WorktreesView.Reduce(onElsewhere, new KeyPressed(Key.Of('D'))).Effects.ShouldBeEmpty();
    }

    [Fact]
    public void OpenTheSessionInsideAWorktreeOnEnter()
    {
        WorktreesViewState onBusy = Press(Loaded, Key.Down, Key.Down, Key.Down, Key.Down);

        WorktreesView.Reduce(onBusy, new KeyPressed(Key.Enter)).Effects.ShouldBe([new OpenWorktreeSession(SessionId.From("sess-fix-3"), Listed.As("fix-the-tests"))]);
        WorktreesView.Reduce(Press(Loaded, Key.Down, Key.Down), new KeyPressed(Key.Enter)).State.Message.ShouldBe(new StatusMessage.NoSessionIn("Northwind.Orders-fix-1"));
    }

    [Fact]
    public void AskToUpdateOnCapitalU()
    {
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('U'))).Effects.ShouldBe([new SelfUpdate()]);
    }

    [Fact]
    public void QuitOnceTheUpdateTabIsOpen()
    {
        WorktreesView.Reduce(Loaded, new UpdateTabOpened()).Effects.ShouldBe([new Quit()]);
    }

    [Fact]
    public void IgnoreTheRetiredKeys()
    {
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of(','))).Effects.ShouldBeEmpty();
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('w'))).Effects.ShouldBeEmpty();
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('e'))).Effects.ShouldBeEmpty();
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('v'))).Effects.ShouldBeEmpty();
    }

    [Fact]
    public void OpenTheTidyUpWhateverIsSelectedOrShown()
    {
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('T'))).Effects.ShouldBe([new OpenTidyUp()]);
        WorktreesView.Reduce(WorktreesViewState.Empty, new KeyPressed(Key.Of('T'))).Effects.ShouldBe([new OpenTidyUp()]);
    }

    [Fact]
    public void GoBackToTheSessionsViewOnEscapeAndQuitHelpAsUsual()
    {
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Escape)).Effects.ShouldBe([new SelectTab(ConsoleTab.Sessions)]);
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('q'))).Effects.ShouldBe([new Quit()]);
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('?'))).Effects.ShouldBe([new ShowHelp()]);
    }

    [Fact]
    public void ReportAProblemOnBang()
    {
        WorktreesView.Reduce(Loaded, new KeyPressed(Key.Of('!'))).Effects.ShouldBe([new ShowProblemReport()]);
    }

    [Fact]
    public void KnowWhetherTheFirstScanHasArrived()
    {
        WorktreesViewState.Empty.List.Loaded.ShouldBeFalse();
        Reduce(WorktreesViewState.Empty, new LoadFailed("git is not installed")).List.Loaded.ShouldBeFalse();
        Loaded.List.Loaded.ShouldBeTrue();
    }

    [Fact]
    public void ShowPartialRowsOnlyWhileUnloaded()
    {
        WorktreesViewState partial = Reduce(WorktreesViewState.Empty, new WorktreeRowsPartial([Dirty, Clean], new ScanCount(2, 55)));

        partial.VisibleRows.ShouldBe([Clean, Dirty]);
        partial.List.Loaded.ShouldBeFalse("the scan has not returned");
        partial.Scanning.ShouldBe(new ScanCount(2, 55));
        partial.Title.Scanning.ShouldBe(new ScanCount(2, 55));
        Reduce(partial, new WorktreeRowsLoaded([Clean, Dirty, Locked])).Scanning.ShouldBe(ScanCount.None);
        Reduce(partial, new LoadFailed("git is not installed")).Scanning.ShouldBe(ScanCount.None);
    }

    [Fact]
    public void KeepTheSelectionFromPartialToFinalRows()
    {
        WorktreesViewState first = Reduce(WorktreesViewState.Empty, new WorktreeRowsPartial([Clean, Dirty], new ScanCount(1, 3)));
        WorktreesViewState moved = Press(first, Key.Down);
        WorktreesViewState more = Reduce(moved, new WorktreeRowsPartial([Clean, Dirty, Locked], new ScanCount(2, 3)));
        WorktreesViewState final = Reduce(more, new WorktreeRowsLoaded([Orphan, Clean, Dirty, Locked]));

        first.Selected.ShouldBe(Clean);
        more.Selected.ShouldBe(Dirty);
        final.Selected.ShouldBe(Dirty, "an orphan read with the last repository sorts first, and the selection stays put");
    }

    [Fact]
    public void IgnorePartialRowsOnceLoaded()
    {
        WorktreesViewState rescanning = Reduce(Loaded, new WorktreeRowsPartial([Clean], new ScanCount(23, 55)));

        rescanning.List.ShouldBe(Loaded.List, "rows on screen never vanish and come back during a rescan");
        rescanning.Scanning.ShouldBe(new ScanCount(23, 55));
        rescanning.Title.Scanning.ShouldBe(new ScanCount(23, 55));
    }

    [Fact]
    public void ShowALoadFailureAsABanner()
    {
        Reduce(Loaded, new LoadFailed("git is not installed")).Banner.ShouldBe(new LoadBanner.Failed("git is not installed"));
    }

    [Theory]
    [InlineData("FIX-2")]
    [InlineData(" fix-2")]
    [InlineData("fix-2 ")]
    public void RefuseATypedNameThatDiffersOnlyInCaseOrSpaces(string typed)
    {
        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(At(Dirty), new ForceConfirmed(Dirty, "fix-2", Typed: typed));

        update.Effects.ShouldBeEmpty();
        update.State.Message.ShouldBe(new StatusMessage.TypedWrongName(typed, "fix-2"));
    }

    [Fact]
    public void ForceOnlyWhenTheTypedTextMatchesAndSayWhatWasTypedOtherwise()
    {
        WorktreesViewState onDirty = At(Dirty);

        ViewUpdate<WorktreesViewState> cancelled = WorktreesView.Reduce(onDirty, new ForceCancelled(Dirty));
        ViewUpdate<WorktreesViewState> blank = WorktreesView.Reduce(onDirty, new ForceConfirmed(Dirty, "fix-2", Typed: string.Empty));
        ViewUpdate<WorktreesViewState> wrong = WorktreesView.Reduce(onDirty, new ForceConfirmed(Dirty, "fix-2", Typed: "fix-9"));
        ViewUpdate<WorktreesViewState> right = WorktreesView.Reduce(onDirty, new ForceConfirmed(Dirty, "fix-2", Typed: "fix-2"));

        cancelled.State.Message.ShouldBe(new StatusMessage.ForceCancelled());
        blank.State.Message.ShouldBe(new StatusMessage.NothingTyped());
        wrong.State.Message.ShouldBe(new StatusMessage.TypedWrongName("fix-9", "fix-2"));
        cancelled.Effects.Concat(blank.Effects).Concat(wrong.Effects).ShouldBeEmpty();
        right.Effects.ShouldBe([new RemoveWorktree(Dirty, Forced: true)]);
        right.State.Message.ShouldBe(new StatusMessage.Working(new RemoveWorktree(Dirty, Forced: true)));
    }

    [Fact]
    public void RefuseAForcedRemovalOnceTheRowShowsALiveSession()
    {
        WorktreeRow nowBusy = Dirty with { Session = new WorktreeSession.Running(SessionId.From("sess-review"), Listed.As("review-fix")) };
        WorktreesViewState rescanned = Reduce(At(Dirty), new WorktreeRowsLoaded([Gone, Busy, Empty, Orphan, Locked, nowBusy, Clean]));

        ViewUpdate<WorktreesViewState> confirmed = WorktreesView.Reduce(rescanned, new ForceConfirmed(Dirty, "fix-2", Typed: "fix-2"));

        confirmed.Effects.ShouldBeEmpty();
        confirmed.State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.LiveSession(Listed.As("review-fix")), OfferForce: false));
    }

    [Fact]
    public void ForceTheConfirmedRowWhenTheScanNoLongerListsIt()
    {
        WorktreesViewState rescanned = Reduce(At(Dirty), new WorktreeRowsLoaded([Gone, Busy, Empty, Orphan, Locked, Clean]));

        ViewUpdate<WorktreesViewState> confirmed = WorktreesView.Reduce(rescanned, new ForceConfirmed(Dirty, "fix-2", Typed: "fix-2"));

        confirmed.Effects.ShouldBe([new RemoveWorktree(Dirty, Forced: true)]);
    }

    [Fact]
    public void LeaveTheHealthToThePaneAndTheStatusLineBlankOnSelect()
    {
        At(Locked).Message.ShouldBe(StatusMessage.None);
        At(Clean).Message.ShouldBe(StatusMessage.None);
    }

    [Fact]
    public void ClearTheLastMessageWhenTheSelectionMovesSoTheNewRowsReasonShows()
    {
        WorktreesViewState afterDelete = At(Clean) with { Message = new StatusMessage.Reported(new RemoveWorktreeOutcome.DeletedFolder("Northwind.Orders.worktrees")) };

        Press(afterDelete, Key.Down).Message.ShouldBe(StatusMessage.None);
        Press(afterDelete, Key.Up).Message.ShouldBe(StatusMessage.None);
        Press(afterDelete, Key.Of('/'), Key.Of('k')).Message.ShouldBe(StatusMessage.None);

        WorktreesViewState filtered = Press(afterDelete, Key.Of('/'), Key.Of('k'), Key.Enter) with { Message = new StatusMessage.Kept() };
        WorktreesViewState cleared = Press(filtered, Key.Escape);
        cleared.List.Filter.Text.ShouldBeEmpty();
        cleared.Message.ShouldBe(StatusMessage.None);
    }

    [Fact]
    public void CopyTheSelectedWorktreesFolder()
    {
        WorktreesViewState onClean = Press(Loaded, Key.Down, Key.Down);

        WorktreesView.Reduce(onClean, new KeyPressed(Key.Of('c'))).Effects.ShouldBe([new CopyFolderPath(Clean.Path)]);
    }

    [Fact]
    public void OpenTheSelectedWorktreeInTheEditorAndFindItsSolution()
    {
        WorktreesViewState onClean = Press(Loaded, Key.Down, Key.Down);

        WorktreesView.Reduce(onClean, new KeyPressed(Key.Of('f'))).Effects.ShouldBe([new OpenFolderInEditor(Clean.Path)]);
        WorktreesView.Reduce(onClean, new KeyPressed(Key.Of('s'))).Effects.ShouldBe([new FindSolution(Clean.Path, "Northwind.Orders")]);
    }

    [Theory]
    [InlineData('c')]
    [InlineData('f')]
    [InlineData('s')]
    public void RefuseAFolderKeyOnALeftoverWhoseFolderIsGone(char key)
    {
        WorktreeRow vanished = Orphan with { FolderExists = false };
        WorktreesViewState state = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([vanished]));

        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(state, new KeyPressed(Key.Of(key)));

        update.Effects.ShouldBeEmpty();
        update.State.Message.ShouldBe(new StatusMessage.LeftoverFolder("fix-service-tests"));
    }

    [Fact]
    public void ActOnALeftoverWhoseFolderStillExists()
    {
        WorktreesViewState state = Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([Orphan]));

        WorktreesView.Reduce(state, new KeyPressed(Key.Of('f'))).Effects.ShouldBe([new OpenFolderInEditor(Orphan.Path)]);
    }

    [Theory]
    [InlineData('c')]
    [InlineData('f')]
    [InlineData('s')]
    public void SayNoWorktreeIsSelectedWhenAFolderKeyIsPressedOnAnEmptyTable(char key)
    {
        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(WorktreesViewState.Empty, new KeyPressed(Key.Of(key)));

        update.Effects.ShouldBeEmpty();
        update.State.Message.ShouldBe(new StatusMessage.NoWorktreeSelected());
    }

    [Fact]
    public void ClearTheMessageItWasAskedToClear()
    {
        StatusMessage message = new StatusMessage.NoPathHere();
        WorktreesViewState shown = Loaded with { Message = message };

        Reduce(shown, new MessageDismissed(message)).Message.ShouldBe(StatusMessage.None);
    }

    [Fact]
    public void KeepANewerMessageWithTheSameWords()
    {
        StatusMessage older = new StatusMessage.NoPathHere();
        StatusMessage newer = new StatusMessage.NoPathHere();
        WorktreesViewState shown = Loaded with { Message = newer };

        Reduce(shown, new MessageDismissed(older)).Message.ShouldBeSameAs(newer);
    }

    [Fact]
    public void AskBeforeDeletingABranchRowWithNothingAtRisk()
    {
        WorktreeRow spike = BranchRow("spike-refunds");

        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(Only(spike), new KeyPressed(Key.Of('d')));

        update.Effects.ShouldBe([new ConfirmDeleteBranch(new BranchToConfirm(FolderPath.From(Repository), BranchName.From("spike-refunds")))]);
    }

    [Fact]
    public void RefuseDOnABranchRowWithCommitsAtRiskAndOfferD()
    {
        WorktreeRow spike = BranchRow("spike-refunds") with { UnpushedCommits = 2 };

        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(Only(spike), new KeyPressed(Key.Of('d')));

        update.Effects.ShouldBeEmpty();
        update.State.Message.ShouldBe(new StatusMessage.NotRemoved(new RemovalReason.UnpushedCommits("spike-refunds", 2), OfferForce: true));
    }

    [Fact]
    public void ForceABranchRowByItsTypedNameAndDeleteTheBranchNotAFolder()
    {
        WorktreeRow spike = BranchRow("spike-refunds") with { UnpushedCommits = 2 };
        DeleteBranch delete = new(new BranchToConfirm(FolderPath.From(Repository), BranchName.From("spike-refunds")));

        ViewUpdate<WorktreesViewState> asked = WorktreesView.Reduce(Only(spike), new KeyPressed(Key.Of('D')));
        ViewUpdate<WorktreesViewState> confirmed = WorktreesView.Reduce(Only(spike), new ForceConfirmed(spike, "spike-refunds", Typed: "spike-refunds"));
        ViewUpdate<WorktreesViewState> wrong = WorktreesView.Reduce(Only(spike), new ForceConfirmed(spike, "spike-refunds", Typed: "spike"));

        asked.Effects.ShouldBe([new ConfirmForceRemove(spike, ConfirmationText: "spike-refunds")]);
        confirmed.Effects.ShouldBe([delete]);
        confirmed.State.Message.ShouldBe(new StatusMessage.Working(delete));
        wrong.Effects.ShouldBeEmpty();
        wrong.State.Message.ShouldBe(new StatusMessage.TypedWrongName("spike", "spike-refunds"));
    }

    [Fact]
    public void RefuseDAndCapitalDOnAnOriginRowAndNeverDeleteOnOrigin()
    {
        WorktreeRow origin = OriginRow("c-new-bug");

        foreach (ViewInput input in new ViewInput[] { new KeyPressed(Key.Of('d')), new KeyPressed(Key.Of('D')), new ForceConfirmed(origin, "c-new-bug", Typed: "c-new-bug") })
        {
            ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(Only(origin), input);

            update.Effects.ShouldBeEmpty();
            update.State.Message.ShouldBe(new StatusMessage.NotDeletedOnOrigin(BranchName.From("c-new-bug")));
        }
    }

    [Fact]
    public void NeverAimAWorktreeRemovalAtTheRepositoryFromARowWithNoFolder()
    {
        WorktreeRow[] noFolder = [BranchRow("spike-refunds"), BranchRow("old-idea") with { UnpushedCommits = 2 }, OriginRow("c-new-bug")];

        foreach (WorktreeRow row in noFolder)
        {
            IEnumerable<ViewEffect> effects =
            [
                .. WorktreesView.Reduce(Only(row), new KeyPressed(Key.Of('d'))).Effects,
                .. WorktreesView.Reduce(Only(row), new KeyPressed(Key.Of('D'))).Effects,
                .. WorktreesView.Reduce(Only(row), new ForceConfirmed(row, row.FolderName, Typed: row.FolderName)).Effects,
            ];

            effects.ShouldNotContain(effect => effect is RemoveWorktree, $"{row.Health.Kind} row");
        }
    }

    [Theory]
    [InlineData('n', WorktreeHealthKind.Branch)]
    [InlineData('o', WorktreeHealthKind.Branch)]
    [InlineData('f', WorktreeHealthKind.Branch)]
    [InlineData('s', WorktreeHealthKind.Branch)]
    [InlineData('\r', WorktreeHealthKind.Branch)]
    [InlineData('n', WorktreeHealthKind.Origin)]
    [InlineData('o', WorktreeHealthKind.Origin)]
    [InlineData('f', WorktreeHealthKind.Origin)]
    [InlineData('s', WorktreeHealthKind.Origin)]
    [InlineData('\r', WorktreeHealthKind.Origin)]
    public void SayARowWithNoFolderHasNoWorktreeForTheFolderAndSessionKeys(char key, WorktreeHealthKind kind)
    {
        WorktreeRow row = kind is WorktreeHealthKind.Branch ? BranchRow("spike-refunds") : OriginRow("spike-refunds");

        ViewUpdate<WorktreesViewState> update = WorktreesView.Reduce(Only(row), new KeyPressed(key == '\r' ? Key.Enter : Key.Of(key)));

        update.Effects.ShouldBeEmpty();
        update.State.Message.ShouldBe(new StatusMessage.NoWorktree(BranchName.From("spike-refunds")));
    }

    [Fact]
    public void OpenThePullRequestCopyTheRepositoryAndPruneItFromARowWithNoFolder()
    {
        PullRequest merged = new(PullRequestHost.GitHub, 298, new Uri("https://github.com/northwind/Northwind.Orders/pull/298"), PullRequestState.Merged, DateTimeOffset.UnixEpoch, new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded());
        WorktreeRow origin = OriginRow("c-new-bug") with { PullRequest = new PullRequestLookup.Found(merged) };

        WorktreesView.Reduce(Only(origin), new KeyPressed(Key.Of('p'))).Effects.ShouldBe([new OpenPullRequest(merged)]);
        WorktreesView.Reduce(Only(origin), new KeyPressed(Key.Of('c'))).Effects.ShouldBe([new CopyFolderPath(FolderPath.From(Repository))]);
        WorktreesView.Reduce(Only(BranchRow("spike-refunds")), new KeyPressed(Key.Of('P'))).Effects.ShouldBe([new PruneRepository(FolderPath.From(Repository))]);
    }

    private static WorktreesViewState Only(WorktreeRow row) => Reduce(WorktreesViewState.Empty, new WorktreeRowsLoaded([row]));

    private static WorktreeRow OriginRow(string branch) => Row(Repository, On(branch), WorktreeHealthKind.Origin, new HealthReason.OnlyOnOrigin());

    private static WorktreesViewState Reduce(WorktreesViewState state, ViewInput input)
    {
        return WorktreesView.Reduce(state, input).State;
    }

    private static Head.OnBranch On(string branch) => new(BranchName.From(branch));

    private static WorktreeRow Row(string path, Head head, WorktreeHealthKind health, HealthReason? reason = null)
    {
        return new WorktreeRow(FolderPath.From(Repository), FolderPath.From(path), head, new WorktreeHealth(health, reason ?? new HealthReason.None()), 0, 0, new LastCommit.Unknown(), new WorktreeSession.None(), 0, OwnerExists: true, FolderExists: true);
    }

    private static WorktreesViewState At(WorktreeRow row) => At(Loaded, row);

    private static WorktreesViewState At(WorktreesViewState state, WorktreeRow row) => state with { List = state.List.Select(row.Key) };

    private static WorktreeRow BranchRow(string branch) => Row(Repository, On(branch), WorktreeHealthKind.Branch, new HealthReason.CheckedOutNowhere());

    private static WorktreesViewState Press(WorktreesViewState state, params Key[] keys)
    {
        return keys.Aggregate(state, (current, key) => WorktreesView.Reduce(current, new KeyPressed(key)).State);
    }
}