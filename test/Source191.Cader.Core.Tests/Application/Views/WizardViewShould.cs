using Source191.Cader.Application;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Views;

/// <summary>The new-session wizard's rules: what is offered, chosen and previewed, where focus goes, and what starts.</summary>
public sealed class WizardViewShould
{
    private const string Root = @"C:\Users\me\source\repos";
    private const string WorktreeRoot = @"D:\worktrees";
    private static readonly string Agents = Path.Combine(Root, "Northwind.Agents");
    private static readonly string Billing = Path.Combine(Root, "Northwind.Billing");
    private static readonly string Templates = Path.Combine(Root, "Northwind.Templates");

    private readonly FakeFolders folders = new FakeFolders()
        .WithDirectory(Path.Combine(Agents, ".git"))
        .WithDirectory(Path.Combine(Billing, ".git"))
        .WithDirectory(Path.Combine(Templates, ".git"));

    private WizardState Opened => WizardState.Open(new RepositoryCatalogue(folders, TestSettings.Current(Root)), [FolderPath.From(Templates)], [], folders, TestSettings.For(Root), new WizardOrigin.Anywhere());

    private WizardState InAgents => Reduce(Opened, new WizardInput.FilterChanged("agents"));

    private WizardState FixedInBilling => WizardState.Open(new RepositoryCatalogue(folders, TestSettings.Current(Root)), [], [], folders, TestSettings.For([Root], WorktreeRoot, WorktreeBase.Head), WizardOrigin.In(FolderPath.From(Billing)));

    // 1.1 Choices, filter and the list.

    [Fact]
    public void OpenWithRecentRepositoriesFirstAndTheFirstChoiceSelected()
    {
        WizardState opened = Opened;

        opened.Rows.Select(Wording.WizardListRow).ShouldBe(["Recent", "  Northwind.Templates", "Folders (no repository)", @"  C:\Users\me\source\repos", "Repositories", "  Northwind.Agents", "  Northwind.Billing"]);
        opened.Choices.Select(choice => choice.Name).ShouldBe(["Northwind.Templates", Root, "Northwind.Agents", "Northwind.Billing"]);
        opened.SelectedIndex.ShouldBe(1, "the selection never rests on a heading");
        opened.Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Name.ShouldBe("Northwind.Templates");
        opened.Focus.ShouldBe(WizardField.RepositoryFilter);
        opened.Problem.ShouldBe(new WizardProblem.None());
        opened.Description.ShouldBeEmpty();
        opened.Mode.ShouldBe(LaunchMode.NewWorktree);
        opened.Base.ShouldBe(WorktreeBase.RemoteDefault);
    }

    [Fact]
    public void NarrowChoicesAsTheFilterChanges()
    {
        WizardState moved = Reduce(Opened, new WizardInput.ListMoved(2));

        WizardState narrowed = Reduce(moved, new WizardInput.FilterChanged("BILL"));

        narrowed.Rows.ShouldBe([new WizardRow.Heading(ChoiceGroup.Repositories), new WizardRow.Offered(new RepositoryChoice("Northwind.Billing", FolderPath.From(Billing), IsRepository: true))], "a group the filter empties loses its heading");
        narrowed.SelectedIndex.ShouldBe(1, "a new filter selects its first choice");
        narrowed.Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Name.ShouldBe("Northwind.Billing");
        Reduce(narrowed, new WizardInput.FilterChanged("nothing matches")).ShouldSatisfyAllConditions(
            empty => empty.Choices.ShouldBeEmpty(),
            empty => empty.SelectedIndex.ShouldBeNull(),
            empty => empty.Chosen.ShouldBeOfType<RepositoryPick.None>());
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("\u200B")]
    public void ListEveryRepositoryForAStraySpace(string invisible)
    {
        WizardState filtered = Reduce(Opened, new WizardInput.FilterChanged(invisible));

        filtered.Filter.ShouldBe(invisible, "the filter is kept as received, so the evidence stays");
        filtered.Problem.ShouldBe(new WizardProblem.None());
        filtered.Choices.Count.ShouldBe(4);
    }

    [Fact]
    public void MoveAndPageTheListWithinBounds()
    {
        Reduce(Opened, new WizardInput.ListMoved(1)).Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Name.ShouldBe(Root, "a move down steps over the Folders heading");
        Reduce(Opened, new WizardInput.ListMoved(20)).Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Name.ShouldBe("Northwind.Billing", "a page past the end stops on the last choice");
        Reduce(Opened, new WizardInput.ListMoved(-1)).Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Name.ShouldBe("Northwind.Templates", "the first choice is as far up as it goes");
        Reduce(Opened, new WizardInput.ChoiceSelected(6)).Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Name.ShouldBe("Northwind.Billing", "the list's own selection is the choice");
        Reduce(Opened, new WizardInput.ChoiceSelected(9)).Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Name.ShouldBe("Northwind.Templates", "an index outside the list changes nothing");
    }

    [Fact]
    public void StepOverAHeading()
    {
        WizardState onTheRoot = Reduce(Opened, new WizardInput.ListMoved(2));

        Reduce(Opened, new WizardInput.ChoiceSelected(2)).SelectedIndex.ShouldBe(3, "the list's own Down onto the Folders heading moves on to the root");
        Reduce(onTheRoot, new WizardInput.ChoiceSelected(2)).SelectedIndex.ShouldBe(1, "its Up onto the heading moves on to the last recent repository");
        Reduce(Opened, new WizardInput.ChoiceSelected(4)).Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Name.ShouldBe("Northwind.Agents", "a click on the Repositories heading selects the first repository");
        Reduce(Opened, new WizardInput.ChoiceSelected(0)).SelectedIndex.ShouldBe(1, "above the first heading there is no choice, so the first choice stays");
        Reduce(onTheRoot, new WizardInput.ListMoved(-10)).SelectedIndex.ShouldBe(1, "Page Up to the top lands on the first choice");
    }

    [Fact]
    public void StartAFolderChoiceInTheFolderKeepingWhere()
    {
        WizardState onTheRoot = Reduce(Reduce(Opened, new WizardInput.ListMoved(1)), new WizardInput.NameChanged("cross-repo notes"));

        WizardUpdate started = WizardView.Reduce(onTheRoot, new WizardInput.Start());

        onTheRoot.Mode.ShouldBe(LaunchMode.NewWorktree, "Where keeps its value");
        onTheRoot.Preview.ShouldBe(Wording.PreviewFolder(Root));
        LaunchPlan plan = started.Effect.ShouldBeOfType<WizardEffect.Launch>().Plan;
        plan.Directory.Value.ShouldBe(Root);
        plan.Place.ShouldBe(new LaunchPlace.CurrentBranch());
        Reduce(onTheRoot, new WizardInput.ListMoved(1)).Preview.ShouldBe(@"Worktree Northwind.Agents-cross-repo-notes under C:\Users\me\source\worktrees, on branch cross-repo-notes.", "moving back to a repository still makes a worktree");
    }

    // 1.2 Confirming the repository.

    [Fact]
    public void ConfirmTheRepositoryAndMoveFocusToName()
    {
        WizardState refused = Reduce(Reduce(Opened, new WizardInput.FilterChanged("nothing matches")), new WizardInput.ConfirmRepository());
        WizardState chosen = Reduce(Reduce(refused, new WizardInput.FilterChanged("agents")), new WizardInput.ConfirmRepository());

        chosen.Focus.ShouldBe(WizardField.Name);
        chosen.Problem.ShouldBe(new WizardProblem.None(), "confirming clears an earlier problem");
        chosen.Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Name.ShouldBe("Northwind.Agents");
    }

    [Fact]
    public void RefuseToConfirmWithNoChoice()
    {
        WizardState listed = Reduce(Opened, new WizardInput.ListMoved(1));
        WizardState empty = Reduce(listed, new WizardInput.FilterChanged("nothing matches"));

        WizardState refused = Reduce(empty, new WizardInput.ConfirmRepository());

        refused.Problem.ShouldBe(new WizardProblem.NoRepository());
        refused.Focus.ShouldBe(WizardField.RepositoryFilter);
    }

    [Fact]
    public void KeepAProblemWhileTheUserTypes()
    {
        WizardState refused = Reduce(Reduce(Opened, new WizardInput.FilterChanged("nothing matches")), new WizardInput.ConfirmRepository());

        Reduce(refused, new WizardInput.FilterChanged("agents")).Problem.ShouldBe(new WizardProblem.NoRepository());
    }

    // 1.3 The preview.

    [Fact]
    public void TakeTheWorktreeRootAndBaseFromTheSettings()
    {
        WizardState opened = WizardState.Open(new RepositoryCatalogue(folders, TestSettings.Current(Root)), [], [], folders, TestSettings.For([Root], WorktreeRoot, WorktreeBase.Head), new WizardOrigin.Anywhere());

        opened.WorktreeRoot.ShouldBe(FolderPath.From(WorktreeRoot));
        opened.Base.ShouldBe(WorktreeBase.Head);
        Reduce(Reduce(opened, new WizardInput.FilterChanged("agents")), new WizardInput.NameChanged("fix 123"))
            .Preview.ShouldBe(@"Worktree Northwind.Agents-fix-123 under D:\worktrees, on branch fix-123.");
    }

    [Theory]
    [InlineData(LaunchMode.CurrentBranch)]
    [InlineData(LaunchMode.NewWorktree)]
    public void OpenOnTheDefaultPlace(LaunchMode place)
    {
        Settings settings = Settings.Resolve([FolderPath.From(Root)], new WorktreeRootChoice.BesideFirstRoot(), EditorChoice.VsCode, WorktreeBase.RemoteDefault, TestSettings.Home, checkForUpdates: Settings.ChecksForUpdatesWhenUnset, defaultPlace: place, diagnosticLog: Settings.DiagnosticLogWhenUnset, beforeBranching: Settings.BeforeBranchingWhenUnset, sessionsRefresh: RefreshTimes.Sessions, worktreesRefresh: RefreshTimes.Worktrees);

        WizardState.Open(new RepositoryCatalogue(folders, TestSettings.Current(Root)), [], [], folders, settings, new WizardOrigin.Anywhere()).Mode.ShouldBe(place);
    }

    [Theory]
    [InlineData(LaunchMode.CurrentBranch)]
    [InlineData(LaunchMode.NewWorktree)]
    public void OpenAFixedFolderOnItsCurrentBranchWhateverTheDefaultPlace(LaunchMode place)
    {
        Settings settings = Settings.Resolve([FolderPath.From(Root)], new WorktreeRootChoice.BesideFirstRoot(), EditorChoice.VsCode, WorktreeBase.RemoteDefault, TestSettings.Home, checkForUpdates: Settings.ChecksForUpdatesWhenUnset, defaultPlace: place, diagnosticLog: Settings.DiagnosticLogWhenUnset, beforeBranching: Settings.BeforeBranchingWhenUnset, sessionsRefresh: RefreshTimes.Sessions, worktreesRefresh: RefreshTimes.Worktrees);

        WizardState.Open(new RepositoryCatalogue(folders, TestSettings.Current(Root)), [], [], folders, settings, WizardOrigin.In(FolderPath.From(Billing))).Mode.ShouldBe(LaunchMode.CurrentBranch);
    }

    [Fact]
    public void PreviewFollowsNameModeAndSelection()
    {
        InAgents.Preview.ShouldBe(@"The name becomes the worktree folder Northwind.Agents-<name> under C:\Users\me\source\worktrees and its branch.");

        Reduce(InAgents, new WizardInput.ModeChanged(LaunchMode.CurrentBranch))
            .Preview.ShouldBe("Runs in Northwind.Agents on its current branch; the name is only the session's label.");

        WizardState named = Reduce(InAgents, new WizardInput.NameChanged("Fix 123"));
        named.Preview.ShouldBe(@"Worktree Northwind.Agents-fix-123 under C:\Users\me\source\worktrees, on branch fix-123.");

        WizardState elsewhere = Reduce(named, new WizardInput.FilterChanged("billing"));
        elsewhere.Preview.ShouldBe(@"Worktree Northwind.Billing-fix-123 under C:\Users\me\source\worktrees, on branch fix-123.");

        Reduce(named, new WizardInput.FilterChanged("nothing matches")).Preview.ShouldBe(string.Empty, "with nothing chosen there is nothing to preview");
    }

    // 1.4 Enter moves on.

    [Fact]
    public void NextFieldMovesNameToDescription()
    {
        WizardState inName = Reduce(InAgents, new WizardInput.ConfirmRepository());

        Reduce(inName, new WizardInput.NextField()).Focus.ShouldBe(WizardField.Description);
        Reduce(Reduce(inName, new WizardInput.FieldFocused(WizardField.Prompt)), new WizardInput.NextField()).Focus.ShouldBe(WizardField.Prompt, "Enter in the prompt is a new line, not a move");
    }

    [Fact]
    public void MoveEnterThroughTheFormInOrder()
    {
        WizardState inName = Reduce(InAgents, new WizardInput.ConfirmRepository());
        WizardState inDescription = Reduce(inName, new WizardInput.NextField());
        WizardState inMode = Reduce(inDescription, new WizardInput.NextField());
        WizardState inBase = Reduce(inMode, new WizardInput.NextField());
        WizardState inBeforeBranching = Reduce(inBase, new WizardInput.NextField());
        WizardState inPrompt = Reduce(inBeforeBranching, new WizardInput.NextField());

        inDescription.Focus.ShouldBe(WizardField.Description);
        inMode.Focus.ShouldBe(WizardField.Mode);
        inBase.Focus.ShouldBe(WizardField.Base);
        inBeforeBranching.Focus.ShouldBe(WizardField.BeforeBranching);
        inPrompt.Focus.ShouldBe(WizardField.Prompt);
        Reduce(inPrompt, new WizardInput.NextField()).Focus.ShouldBe(WizardField.Prompt);
    }

    [Fact]
    public void FollowFocusMovedByTheTerminal()
    {
        Reduce(InAgents, new WizardInput.FieldFocused(WizardField.Base)).Focus.ShouldBe(WizardField.Base);
    }

    // 1.5 Start and cancel.

    [Fact]
    public void StartRefusesNoRepositoryBlankNameAndPlanProblemsWithTheRightFocus()
    {
        WizardState nothingChosen = Reduce(Opened, new WizardInput.FilterChanged("nothing matches"));
        WizardUpdate noRepository = WizardView.Reduce(nothingChosen, new WizardInput.Start());
        noRepository.ShouldSatisfyAllConditions(
            update => update.Effect.ShouldBe(new WizardEffect.None()),
            update => update.State.Problem.ShouldBe(new WizardProblem.NoRepository()),
            update => update.State.Focus.ShouldBe(WizardField.RepositoryFilter));

        WizardState blank = Reduce(Reduce(InAgents, new WizardInput.FieldFocused(WizardField.Prompt)), new WizardInput.NameChanged("   "));
        WizardUpdate noName = WizardView.Reduce(blank, new WizardInput.Start());
        noName.ShouldSatisfyAllConditions(
            update => update.Effect.ShouldBe(new WizardEffect.None()),
            update => update.State.Problem.ShouldBe(new WizardProblem.Refused(new LaunchProblem.InvalidName(NameProblem.Missing))),
            update => update.State.Focus.ShouldBe(WizardField.Name));
    }

    [Fact]
    public void StartWithTheDescriptionTyped()
    {
        WizardState described = Reduce(Fill(InAgents), new WizardInput.DescriptionChanged("Chase the stock import"));

        WizardView.Reduce(described, new WizardInput.Start()).Effect.ShouldBeOfType<WizardEffect.Launch>().Plan.Description.ShouldBe(new OptionalDescription.Given(SessionDescription.From("Chase the stock import")));
    }

    [Fact]
    public void StayOpenOnADescriptionThatIsRefused()
    {
        WizardState described = Reduce(Fill(InAgents), new WizardInput.DescriptionChanged(new string('a', 201)));

        WizardUpdate refused = WizardView.Reduce(described, new WizardInput.Start());

        refused.Effect.ShouldBeOfType<WizardEffect.None>();
        refused.State.Focus.ShouldBe(WizardField.Description);
        refused.State.Problem.ShouldBe(new WizardProblem.Refused(new LaunchProblem.InvalidDescription(SessionDescriptionProblem.TooLong)));
    }

    [Fact]
    public void MoveEnterFromAFixedFoldersDescriptionToThePrompt()
    {
        WizardState inDescription = Reduce(FixedInBilling, new WizardInput.FieldFocused(WizardField.Description));

        Reduce(inDescription, new WizardInput.NextField()).Focus.ShouldBe(WizardField.Prompt);
    }

    [Fact]
    public void StartYieldsALaunchEffect()
    {
        WizardState filled = Fill(InAgents);

        WizardUpdate started = WizardView.Reduce(filled, new WizardInput.Start());

        WizardEffect.Launch launch = started.Effect.ShouldBeOfType<WizardEffect.Launch>();
        launch.ShouldBe(new WizardEffect.Launch(launch.Plan), "starting always opens the session's tab, so the effect carries only the plan");
        launch.Plan.ShouldSatisfyAllConditions(
            plan => plan.Directory.Value.ShouldBe(@"C:\Users\me\source\worktrees\Northwind.Agents-fix-123"),
            plan => plan.Name.Value.ShouldBe("Fix 123"),
            plan => plan.Place.ShouldBeOfType<LaunchPlace.NewWorktree>(),
            plan => plan.Base.ShouldBe(WorktreeBase.Head),
            plan => plan.OpeningPrompt.ShouldBe(new OpeningPrompt.Text("Read the README")));
    }

    [Fact]
    public void ChangeBeforeBranchingAndStartWithTheChoiceLeavingTheSettingsAlone()
    {
        WizardState named = Reduce(Reduce(InAgents, new WizardInput.NameChanged("Fix 123")), new WizardInput.BeforeBranchingChanged(BeforeBranching.None));

        WizardUpdate started = WizardView.Reduce(named, new WizardInput.Start());

        InAgents.BeforeBranching.ShouldBe(Settings.BeforeBranchingWhenUnset);
        named.BeforeBranching.ShouldBe(BeforeBranching.None);
        started.Effect.ShouldBeOfType<WizardEffect.Launch>().Plan.BeforeBranching.ShouldBe(BeforeBranching.None);
    }

    /// <summary>The saved setting is what the wizard opens on, and so what an unchanged launch does.</summary>
    [Theory]
    [InlineData(BeforeBranching.Fetch)]
    [InlineData(BeforeBranching.Pull)]
    [InlineData(BeforeBranching.None)]
    public void StartWithTheSavedBeforeBranching(BeforeBranching choice)
    {
        Settings settings = Settings.Resolve([FolderPath.From(Root)], new WorktreeRootChoice.BesideFirstRoot(), EditorChoice.VsCode, WorktreeBase.RemoteDefault, TestSettings.Home, checkForUpdates: Settings.ChecksForUpdatesWhenUnset, defaultPlace: Settings.PlaceWhenUnset, diagnosticLog: Settings.DiagnosticLogWhenUnset, beforeBranching: choice, sessionsRefresh: RefreshTimes.Sessions, worktreesRefresh: RefreshTimes.Worktrees);
        WizardState opened = WizardState.Open(new RepositoryCatalogue(folders, TestSettings.Current(Root)), [], [], folders, settings, new WizardOrigin.Anywhere());

        WizardUpdate started = WizardView.Reduce(Reduce(opened, new WizardInput.NameChanged("Fix 123")), new WizardInput.Start());

        opened.BeforeBranching.ShouldBe(choice);
        started.Effect.ShouldBeOfType<WizardEffect.Launch>().Plan.BeforeBranching.ShouldBe(choice);
    }

    [Fact]
    public void StartWithTheDefaultsMakesAWorktree()
    {
        WizardState named = Reduce(InAgents, new WizardInput.NameChanged("Fix 123"));

        WizardUpdate started = WizardView.Reduce(named, new WizardInput.Start());

        LaunchPlan plan = started.Effect.ShouldBeOfType<WizardEffect.Launch>().Plan;
        plan.Directory.Value.ShouldBe(@"C:\Users\me\source\worktrees\Northwind.Agents-fix-123");
        plan.Place.ShouldBeOfType<LaunchPlace.NewWorktree>();
    }

    [Fact]
    public void StartReusesAWorktreeFolderThatExists()
    {
        folders.WithDirectory(@"C:\Users\me\source\worktrees\Northwind.Agents-fix-123");

        WizardUpdate started = WizardView.Reduce(Fill(InAgents), new WizardInput.Start());

        started.Effect.ShouldBeOfType<WizardEffect.Launch>().Plan.Place.ShouldBeOfType<LaunchPlace.ExistingWorktree>();
    }

    [Fact]
    public void CancelYieldsClose()
    {
        WizardUpdate cancelled = WizardView.Reduce(Fill(InAgents), new WizardInput.Cancel());

        cancelled.Effect.ShouldBe(new WizardEffect.Close());
    }

    // 1.6 A fixed directory.

    [Fact]
    public void FixedDirectoryHidesTheChooserAndWorktreeControls()
    {
        WizardState fixedInBilling = FixedInBilling;

        fixedInBilling.ShowsChooser.ShouldBeFalse();
        Opened.ShowsChooser.ShouldBeTrue();
        fixedInBilling.Focus.ShouldBe(WizardField.Name);
        fixedInBilling.Chosen.ShouldBe(new RepositoryPick.Picked(new RepositoryChoice("Northwind.Billing", FolderPath.From(Billing), IsRepository: true)));
        fixedInBilling.Base.ShouldBe(WorktreeBase.Head, "the default base still comes from settings");
    }

    [Fact]
    public void StartAndOpenATabOnEnterInAFixedFoldersName()
    {
        WizardState named = Reduce(FixedInBilling, new WizardInput.NameChanged("Refund retry policy"));

        WizardUpdate started = WizardView.Reduce(named, new WizardInput.NextField());
        WizardUpdate blank = WizardView.Reduce(FixedInBilling, new WizardInput.NextField());

        WizardEffect.Launch launch = started.Effect.ShouldBeOfType<WizardEffect.Launch>();
        launch.ShouldBe(WizardView.Reduce(named, new WizardInput.Start()).Effect, "Enter in the name starts as F5 does");
        launch.Plan.Directory.Value.ShouldBe(Billing);
        blank.Effect.ShouldBeOfType<WizardEffect.None>();
        blank.State.Problem.ShouldBe(new WizardProblem.Refused(new LaunchProblem.InvalidName(NameProblem.Missing)));
    }

    [Fact]
    public void FixedDirectoryStartsInThatFolder()
    {
        WizardState named = Reduce(FixedInBilling, new WizardInput.NameChanged("Refund retry policy"));

        WizardUpdate started = WizardView.Reduce(named, new WizardInput.Start());

        LaunchPlan plan = started.Effect.ShouldBeOfType<WizardEffect.Launch>().Plan;
        plan.Directory.Value.ShouldBe(Billing);
        plan.Place.ShouldBe(new LaunchPlace.CurrentBranch());
        named.Preview.ShouldBe("Runs in Northwind.Billing on its current branch; the name is only the session's label.");
    }

    // 1.7 One list, two ways in.

    [Fact]
    public void ArrowsInTheFilterDriveTheListAndLettersInTheListReturnToTheFilter()
    {
        WizardState inList = Reduce(Opened, new WizardInput.ListMoved(1));
        inList.Focus.ShouldBe(WizardField.RepositoryList);
        inList.Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Name.ShouldBe(Root);

        Reduce(inList, new WizardInput.FilterChanged("t")).Focus.ShouldBe(WizardField.RepositoryFilter);

        WizardState emptyList = Reduce(Opened, new WizardInput.FilterChanged("nothing matches"));
        Reduce(emptyList, new WizardInput.ListMoved(1)).Focus.ShouldBe(WizardField.RepositoryList, "an arrow still moves focus to an empty list");
    }

    // 1.8 Echoes from the controls are harmless.

    public static TheoryData<WizardInput> Echoes =>
    [
        new WizardInput.FilterChanged("north"),
        new WizardInput.ChoiceSelected(1),
        new WizardInput.NameChanged("Fix 123"),
        new WizardInput.ModeChanged(LaunchMode.CurrentBranch),
        new WizardInput.BaseChanged(WorktreeBase.Head),
        new WizardInput.BeforeBranchingChanged(BeforeBranching.Pull),
        new WizardInput.PromptChanged("Read the README"),
        new WizardInput.FieldFocused(WizardField.Prompt),
        new WizardInput.ConfirmRepository(),
    ];

    [Theory]
    [MemberData(nameof(Echoes))]
    public void BeIdempotentForARepeatedInput(WizardInput input)
    {
        WizardState moved = Reduce(Reduce(Opened, new WizardInput.FilterChanged("north")), new WizardInput.ListMoved(2));
        WizardState once = Reduce(moved, input);

        Reduce(once, input).ShouldBe(once);
    }

    [Fact]
    public void KeepTheMovedSelectionWhenTheSameFilterTextArrivesAgain()
    {
        WizardState moved = Reduce(Reduce(Opened, new WizardInput.FilterChanged("north")), new WizardInput.ListMoved(2));

        Reduce(moved, new WizardInput.FilterChanged("north")).SelectedIndex.ShouldBe(3);
    }

    private static readonly WizardInput[] StateOnlyInputs =
    [
        new WizardInput.FilterChanged("agents"),
        new WizardInput.ListMoved(1),
        new WizardInput.ChoiceSelected(1),
        new WizardInput.NameChanged("Fix 123"),
        new WizardInput.ModeChanged(LaunchMode.CurrentBranch),
        new WizardInput.BaseChanged(WorktreeBase.Head),
        new WizardInput.BeforeBranchingChanged(BeforeBranching.Pull),
        new WizardInput.PromptChanged("Read the README"),
        new WizardInput.FieldFocused(WizardField.Prompt),
        new WizardInput.ConfirmRepository(),
        new WizardInput.NextField(),
    ];

    public static TheoryData<WizardInput> InputsThatOnlyChangeState => [.. StateOnlyInputs.AsEnumerable()];

    [Theory]
    [MemberData(nameof(InputsThatOnlyChangeState))]
    public void GiveNoEffectForAnyInputButStartAndCancel(WizardInput input)
    {
        // With nothing to do before branching, so confirming the repository asks for no early fetch either.
        WizardState nothingBefore = Reduce(Opened, new WizardInput.BeforeBranchingChanged(BeforeBranching.None));

        WizardView.Reduce(nothingBefore, input).Effect.ShouldBe(new WizardEffect.None());
    }

    private static WizardState Fill(WizardState state)
    {
        return new WizardInput[]
        {
            new WizardInput.NameChanged("Fix 123"),
            new WizardInput.BaseChanged(WorktreeBase.Head),
            new WizardInput.PromptChanged("Read the README"),
        }.Aggregate(state, Reduce);
    }

    private static WizardState Reduce(WizardState state, WizardInput input) => WizardView.Reduce(state, input).State;

    // Drafts: F6 steps through them, F8 discards the one shown, Start replaces it.

    private static LaunchDraft Draft(string folder, string name) =>
        new(DraftId.New(), FolderPath.From(folder), FolderPath.From(folder), name, $"About {name}", $"Work on {name}", LaunchMode.NewWorktree, WorktreeBase.Head, BeforeBranching.None, Fixtures.Noon);

    private WizardState WithDrafts(params LaunchDraft[] drafts) =>
        WizardState.Open(new RepositoryCatalogue(folders, TestSettings.Current(Root)), [], drafts, folders, TestSettings.For(Root), new WizardOrigin.Anywhere());

    [Fact]
    public void ShowTheNextDraftAndGoRoundAgain()
    {
        LaunchDraft agents = Draft(Agents, "fix-agents");
        LaunchDraft billing = Draft(Billing, "fix-billing");
        WizardState filtered = Reduce(WithDrafts(agents, billing), new WizardInput.FilterChanged("agents"));

        WizardState second = Reduce(filtered, new WizardInput.NextDraft());
        WizardState first = Reduce(second, new WizardInput.NextDraft());

        second.Name.ShouldBe("fix-billing");
        second.Filter.ShouldBeEmpty("the draft's folder is listed whatever was typed in the filter");
        second.Chosen.ShouldBeOfType<RepositoryPick.Picked>().Choice.Path.ShouldBe(FolderPath.From(Billing));
        first.Name.ShouldBe("fix-agents");
        first.Drafts.Shown.ShouldBe(0);
    }

    [Fact]
    public void DoNothingOnF6OrF8WithNoDraftAndOnF6WithOne()
    {
        WizardState none = Opened;
        WizardView.Reduce(none, new WizardInput.NextDraft()).ShouldBe(new WizardUpdate(none, new WizardEffect.None()));
        WizardView.Reduce(none, new WizardInput.DiscardDraft()).ShouldBe(new WizardUpdate(none, new WizardEffect.None()));
        WizardState one = WithDrafts(Draft(Agents, "fix-agents"));
        Reduce(one, new WizardInput.NextDraft()).ShouldBe(one);
    }

    [Fact]
    public void DiscardTheShownDraftAndShowTheNext()
    {
        LaunchDraft agents = Draft(Agents, "fix-agents");
        LaunchDraft billing = Draft(Billing, "fix-billing");

        WizardUpdate update = WizardView.Reduce(WithDrafts(agents, billing), new WizardInput.DiscardDraft());

        update.Effect.ShouldBe(new WizardEffect.ForgetDraft(agents.Id));
        update.State.Drafts.Offered.ShouldBe([billing]);
        update.State.Name.ShouldBe("fix-billing");
    }

    [Fact]
    public void KeepWhatWasTypedOnF6WithOneDraft()
    {
        WizardState typed = Reduce(WithDrafts(Draft(Agents, "fix-agents")), new WizardInput.NameChanged("fix-orders"));

        Reduce(typed, new WizardInput.NextDraft()).Name.ShouldBe("fix-orders");
    }

    [Fact]
    public void DiscardTheMiddleDraftAndShowTheOneAfterIt()
    {
        LaunchDraft agents = Draft(Agents, "fix-agents");
        LaunchDraft billing = Draft(Billing, "fix-billing");
        LaunchDraft templates = Draft(Templates, "fix-templates");
        WizardState middle = Reduce(WithDrafts(agents, billing, templates), new WizardInput.NextDraft());

        WizardUpdate update = WizardView.Reduce(middle, new WizardInput.DiscardDraft());

        update.Effect.ShouldBe(new WizardEffect.ForgetDraft(billing.Id));
        update.State.Drafts.Offered.ShouldBe([agents, templates]);
        update.State.Name.ShouldBe("fix-templates");
    }

    [Fact]
    public void FillInAWorktreeDraftOnAFixedFolderOnItsCurrentBranch()
    {
        LaunchDraft billing = Draft(Billing, "fix-billing");

        WizardState shown = WizardState.Open(new RepositoryCatalogue(folders, TestSettings.Current(Root)), [], [billing], folders, TestSettings.For(Root), WizardOrigin.In(FolderPath.From(Billing)));

        shown.Name.ShouldBe("fix-billing");
        shown.Mode.ShouldBe(LaunchMode.CurrentBranch, "a fixed folder has no worktree choice");
    }

    [Fact]
    public void ClearToTheSettingsButKeepTheFolderWhenTheLastDraftIsDiscarded()
    {
        LaunchDraft billing = Draft(Billing, "fix-billing");
        WizardState shown = WithDrafts(billing);

        WizardUpdate update = WizardView.Reduce(shown, new WizardInput.DiscardDraft());

        update.Effect.ShouldBe(new WizardEffect.ForgetDraft(billing.Id));
        update.State.Drafts.Offered.ShouldBeEmpty();
        update.State.Name.ShouldBeEmpty();
        update.State.Description.ShouldBeEmpty();
        update.State.Prompt.ShouldBeEmpty();
        update.State.Mode.ShouldBe(Opened.Mode);
        update.State.Base.ShouldBe(Opened.Base);
        update.State.BeforeBranching.ShouldBe(Opened.BeforeBranching);
        update.State.Chosen.ShouldBe(shown.Chosen);
    }

    [Fact]
    public void ForgetNoDraftOnCancel()
    {
        WizardView.Reduce(WithDrafts(Draft(Agents, "fix-agents")), new WizardInput.Cancel()).Effect.ShouldBe(new WizardEffect.Close());
    }

    [Fact]
    public void StartAPlanThatReplacesTheShownDraft()
    {
        LaunchDraft agents = Draft(Agents, "fix-agents");

        WizardEffect started = WizardView.Reduce(WithDrafts(agents), new WizardInput.Start()).Effect;

        started.ShouldBeOfType<WizardEffect.Launch>().Plan.ReplacesDraft.ShouldBe(new PriorDraft.Shown(agents.Id));
        WizardView.Reduce(Fill(InAgents), new WizardInput.Start()).Effect.ShouldBeOfType<WizardEffect.Launch>().Plan.ReplacesDraft.ShouldBe(new PriorDraft.None());
    }

    [Fact]
    public void KeepTheSelectionWhenAnArrowMovesInAnEmptyList()
    {
        WizardState nothingShown = Opened with { Filter = "nothing matches" };

        Reduce(nothingShown, new WizardInput.ListMoved(1)).SelectedIndex.ShouldBe(Opened.SelectedIndex);
    }

    [Fact]
    public void MoveDownFromAHeadingClickedWithNoSelection()
    {
        WizardState unselected = Opened with { SelectedIndex = null };

        Reduce(unselected, new WizardInput.ChoiceSelected(2)).SelectedIndex.ShouldBe(3, "with nothing selected a click on the Folders heading moves on to the root below it");
    }

    [Fact]
    public void SelectTheFirstChoiceAndRefuseOneBeyondTheLast()
    {
        WizardState onTheLast = Reduce(Opened, new WizardInput.ListMoved(2));
        WizardState first = Reduce(onTheLast, new WizardInput.ChoiceSelected(0));
        WizardState beyond = Reduce(Opened, new WizardInput.ChoiceSelected(Opened.Rows.Count));

        first.SelectedIndex.ShouldBe(1);
        beyond.SelectedIndex.ShouldBe(1);
    }

    // The early fetch.

    [Fact]
    public void AskToFetchWhenTheRepositoryIsConfirmed()
    {
        WizardEffect.Prefetch inAgents = new(FolderPath.From(Agents));

        WizardView.Reduce(InAgents, new WizardInput.ConfirmRepository()).Effect.ShouldBe(inAgents, "Enter on it");
        WizardView.Reduce(InAgents, new WizardInput.FieldFocused(WizardField.Name)).Effect.ShouldBe(inAgents, "Tab from the list");
        WizardView.Reduce(InAgents, new WizardInput.FieldFocused(WizardField.Prompt)).Effect.ShouldBe(inAgents, "a click on a later field");
        WizardView.Reduce(Reduce(InAgents, new WizardInput.FieldFocused(WizardField.RepositoryList)), new WizardInput.NextField()).Effect.ShouldBe(inAgents, "moving on from the list");
    }

    [Fact]
    public void AskOncePerRepository()
    {
        WizardState confirmed = Reduce(InAgents, new WizardInput.ConfirmRepository());

        WizardView.Reduce(confirmed, new WizardInput.FieldFocused(WizardField.Mode)).Effect.ShouldBe(new WizardEffect.None());
        WizardView.Reduce(confirmed, new WizardInput.NameChanged("fix-123")).Effect.ShouldBe(new WizardEffect.None());
        WizardView.Reduce(Reduce(Reduce(confirmed, new WizardInput.FilterChanged("agents ")), new WizardInput.FilterChanged("agents")), new WizardInput.ConfirmRepository()).Effect.ShouldBe(new WizardEffect.None(), "confirmed again");
    }

    [Fact]
    public void AskAgainForAnotherRepository()
    {
        WizardState confirmed = Reduce(InAgents, new WizardInput.ConfirmRepository());

        WizardUpdate billing = WizardView.Reduce(Reduce(confirmed, new WizardInput.FilterChanged("billing")), new WizardInput.ConfirmRepository());

        billing.Effect.ShouldBe(new WizardEffect.Prefetch(FolderPath.From(Billing)));
    }

    [Fact]
    public void NotAskWhileTheCursorMoves()
    {
        WizardInput[] moves = [new WizardInput.ListMoved(1), new WizardInput.ListMoved(1), new WizardInput.ChoiceSelected(6), new WizardInput.ListMoved(-1), new WizardInput.FilterChanged("north")];
        WizardState state = Reduce(InAgents, new WizardInput.ConfirmRepository());

        foreach (WizardInput move in moves)
        {
            WizardUpdate update = WizardView.Reduce(state, move);
            update.Effect.ShouldBe(new WizardEffect.None(), move.ToString());
            state = update.State;
        }
    }

    [Fact]
    public void NotAskForARepositoryTheCursorReachesAfterConfirmingAnother()
    {
        WizardUpdate templates = WizardView.Reduce(Opened, new WizardInput.ConfirmRepository());

        templates.Effect.ShouldBe(new WizardEffect.Prefetch(FolderPath.From(Templates)));
        WizardView.Reduce(templates.State, new WizardInput.ListMoved(20)).Effect.ShouldBe(new WizardEffect.None(), "a move down to Northwind.Billing withdraws the confirmed repository");
        WizardView.Reduce(templates.State, new WizardInput.ChoiceSelected(6)).Effect.ShouldBe(new WizardEffect.None(), "so does a click on Northwind.Billing");
    }

    [Theory]
    [InlineData(LaunchMode.CurrentBranch, WorktreeBase.RemoteDefault, BeforeBranching.Fetch)]
    [InlineData(LaunchMode.NewWorktree, WorktreeBase.Head, BeforeBranching.Pull)]
    [InlineData(LaunchMode.NewWorktree, WorktreeBase.RemoteDefault, BeforeBranching.None)]
    public void NotAskForCurrentBranchHeadOrNothing(LaunchMode mode, WorktreeBase worktreeBase, BeforeBranching choice)
    {
        WizardState chosen = new WizardInput[]
        {
            new WizardInput.ModeChanged(mode),
            new WizardInput.BaseChanged(worktreeBase),
            new WizardInput.BeforeBranchingChanged(choice),
        }.Aggregate(InAgents, Reduce);

        WizardView.Reduce(chosen, new WizardInput.ConfirmRepository()).Effect.ShouldBe(new WizardEffect.None());
    }

    [Fact]
    public void AskWhenBeforeBranchingTurnsToFetchAfterConfirming()
    {
        WizardState confirmed = Reduce(Reduce(InAgents, new WizardInput.BeforeBranchingChanged(BeforeBranching.None)), new WizardInput.ConfirmRepository());

        WizardView.Reduce(confirmed, new WizardInput.BeforeBranchingChanged(BeforeBranching.Pull)).Effect.ShouldBe(new WizardEffect.Prefetch(FolderPath.From(Agents)));
    }

    [Fact]
    public void NotAskForAFolderChoice()
    {
        WizardState onTheRoot = Reduce(Opened, new WizardInput.ListMoved(1));

        WizardView.Reduce(onTheRoot, new WizardInput.ConfirmRepository()).Effect.ShouldBe(new WizardEffect.None());
    }

    [Fact]
    public void NotAskOnAFixedFolder()
    {
        WizardState inBilling = Reduce(FixedInBilling, new WizardInput.BaseChanged(WorktreeBase.RemoteDefault));

        WizardView.Reduce(inBilling, new WizardInput.FieldFocused(WizardField.Prompt)).Effect.ShouldBe(new WizardEffect.None());
        WizardView.Reduce(inBilling, new WizardInput.ModeChanged(LaunchMode.NewWorktree)).Effect.ShouldBe(new WizardEffect.None());
    }
}