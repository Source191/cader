using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application.Launch;

public sealed class LaunchPlanShould
{
    private static readonly RepositoryChoice Repository = new("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders"), IsRepository: true);
    private static readonly RepositoryChoice NoRepository = new(@"C:\repos", FolderPath.From(@"C:\repos"), IsRepository: false);

    private static readonly FolderPath WorktreeRoot = FolderPath.From(@"C:\Users\me\source\worktrees");

    private static readonly LaunchRequest Default = new(
        Repository,
        NameText: "Fix #123: flaky tests!",
        Mode: LaunchMode.CurrentBranch,
        Base: WorktreeBase.RemoteDefault,
        OpeningPromptText: string.Empty,
        BeforeBranching: BeforeBranching.Fetch);

    [Theory]
    [InlineData(BeforeBranching.Fetch)]
    [InlineData(BeforeBranching.Pull)]
    [InlineData(BeforeBranching.None)]
    public void CarryWhatHappensBeforeBranchingIntoThePlan(BeforeBranching choice)
    {
        LaunchPlanBuilder.Build(Default with { Mode = LaunchMode.NewWorktree, BeforeBranching = choice }, WorktreeRoot, _ => false).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.BeforeBranching.ShouldBe(choice);
        LaunchPlanBuilder.Build(Default with { BeforeBranching = choice }, WorktreeRoot, _ => false).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.BeforeBranching.ShouldBe(choice);
    }

    [Fact]
    public void CarryTheDescriptionTyped()
    {
        LaunchPlan plan = LaunchPlanBuilder.Build(Default with { DescriptionText = " Chase the\nstock import " }, WorktreeRoot, _ => false).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Description.ShouldBe(new OptionalDescription.Given(SessionDescription.From("Chase the stock import")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n ")]
    public void CarryNoDescriptionFromABlankBox(string typed)
    {
        LaunchPlanBuilder.Build(Default with { DescriptionText = typed }, WorktreeRoot, _ => false).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Description.ShouldBe(new OptionalDescription.None());
    }

    [Fact]
    public void RefuseADescriptionThatIsTooLong()
    {
        LaunchPlanBuilder.Build(Default with { DescriptionText = new string('a', 201) }, WorktreeRoot, _ => false).ShouldBe(new LaunchPlanResult.Refused(new LaunchProblem.InvalidDescription(SessionDescriptionProblem.TooLong)));
    }

    [Fact]
    public void RefuseTheNameBeforeTheDescription()
    {
        LaunchPlanBuilder.Build(Default with { NameText = string.Empty, DescriptionText = new string('a', 201) }, WorktreeRoot, _ => false).ShouldBe(new LaunchPlanResult.Refused(new LaunchProblem.InvalidName(NameProblem.Missing)));
    }

    [Fact]
    public void StartInTheRepositoryOnTheCurrentBranchByDefault()
    {
        LaunchPlan plan = LaunchPlanBuilder.Build(Default, WorktreeRoot, folderExists: _ => false).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Directory.Value.ShouldBe(@"C:\repos\Northwind.Orders");
        plan.Place.ShouldBe(new LaunchPlace.CurrentBranch());
        plan.Name.Value.ShouldBe("Fix #123: flaky tests!");
    }

    [Fact]
    public void DropABlankOpeningPromptSoTheSessionStartsIdle()
    {
        LaunchPlanBuilder.Build(Default, WorktreeRoot, _ => false).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.OpeningPrompt.ShouldBe(new OpeningPrompt.None());
        LaunchPlanBuilder.Build(Default with { OpeningPromptText = "  Fix the test " }, WorktreeRoot, _ => false).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.OpeningPrompt.ShouldBe(new OpeningPrompt.Text("Fix the test"));
    }

    [Fact]
    public void PlaceANewWorktreeUnderTheWorktreeRoot()
    {
        LaunchPlan plan = LaunchPlanBuilder.Build(Default with { Mode = LaunchMode.NewWorktree }, WorktreeRoot, _ => false).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Directory.Value.ShouldBe(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-123-flaky-tests");
        plan.Place.ShouldBeOfType<LaunchPlace.NewWorktree>().Worktree.Branch.ShouldBe(BranchName.From("fix-123-flaky-tests"));
        plan.Base.ShouldBe(WorktreeBase.RemoteDefault);
    }

    [Fact]
    public void ReuseAnExistingFolderUnderTheWorktreeRoot()
    {
        LaunchPlan plan = LaunchPlanBuilder.Build(Default with { Mode = LaunchMode.NewWorktree }, WorktreeRoot, folderExists: path => path.EndsWith("flaky-tests", StringComparison.Ordinal)).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Place.ShouldBeOfType<LaunchPlace.ExistingWorktree>();
        plan.Directory.Value.ShouldBe(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-123-flaky-tests");
    }

    [Fact]
    public void RefuseAWorktreeWhenTheNameHasNoLettersOrDigits()
    {
        LaunchPlanResult result = LaunchPlanBuilder.Build(Default with { NameText = "!!!", Mode = LaunchMode.NewWorktree }, WorktreeRoot, _ => false);

        result.ShouldBe(new LaunchPlanResult.Refused(new LaunchProblem.WorktreeNeedsLetters()));
    }

    [Fact]
    public void StartAFolderChoiceInTheFolderWhateverWhereSays()
    {
        LaunchPlan plan = LaunchPlanBuilder.Build(Default with { Repository = NoRepository, Mode = LaunchMode.NewWorktree }, WorktreeRoot, _ => false).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Directory.Value.ShouldBe(@"C:\repos");
        plan.Place.ShouldBe(new LaunchPlace.CurrentBranch());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ReportAnInvalidName(string name)
    {
        LaunchPlanResult result = LaunchPlanBuilder.Build(Default with { NameText = name }, WorktreeRoot, _ => false);

        result.ShouldBe(new LaunchPlanResult.Refused(new LaunchProblem.InvalidName(NameProblem.Missing)));
    }

    [Theory]
    [InlineData("- fix the tests")]
    [InlineData("--dangerously-skip-permissions")]
    [InlineData("  -p something")]
    public void RefuseAnOpeningPromptThatStartsWithADash(string prompt)
    {
        LaunchPlanResult result = LaunchPlanBuilder.Build(Default with { OpeningPromptText = prompt }, WorktreeRoot, _ => false);

        result.ShouldBe(new LaunchPlanResult.Refused(new LaunchProblem.PromptLooksLikeAnOption()));
    }

    [Fact]
    public void LaunchAnOpeningPromptWithADashInsideIt()
    {
        LaunchPlanBuilder.Build(Default with { OpeningPromptText = "Fix the tests - all of them" }, WorktreeRoot, _ => false)
            .ShouldBeOfType<LaunchPlanResult.Planned>().Plan.OpeningPrompt.ShouldBe(new OpeningPrompt.Text("Fix the tests - all of them"));
    }

    [Fact]
    public void PlanANameWithoutTheBlanksAroundIt()
    {
        LaunchPlanResult result = LaunchPlanBuilder.Build(Default with { NameText = " fix-login" }, WorktreeRoot, _ => false);

        result.ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Name.Value.ShouldBe("fix-login");
    }

    [Fact]
    public void LaunchANameWithASemicolon()
    {
        LaunchPlanResult result = LaunchPlanBuilder.Build(Default with { NameText = "fix a;b" }, WorktreeRoot, _ => false);

        result.ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Name.Value.ShouldBe("fix a;b");
    }
}