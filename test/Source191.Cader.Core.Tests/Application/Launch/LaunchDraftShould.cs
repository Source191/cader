using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Core.Tests.Application.Launch;

public sealed class LaunchDraftShould
{
    private static readonly RepositoryChoice Repository = new("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders"), IsRepository: true);
    private static readonly FolderPath WorktreeRoot = FolderPath.From(@"C:\Users\me\source\worktrees");
    private static readonly DraftId Id = DraftId.From("0f8fad5bd9cb469fa16570867728950e");

    private static readonly LaunchRequest Request = new(
        Repository,
        NameText: "fix-tests",
        Mode: LaunchMode.NewWorktree,
        Base: WorktreeBase.Head,
        OpeningPromptText: " Fix the flaky orders tests ",
        BeforeBranching: BeforeBranching.Pull)
    {
        DescriptionText = "Flaky orders suite",
    };

    [Fact]
    public void KeepEverythingThePlanWasMadeFrom()
    {
        LaunchDraft draft = Planned(Request, folderExists: false).Draft(Id, Fixtures.Noon);

        draft.ShouldBe(new LaunchDraft(
            Id,
            Repository.Path,
            FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-tests"),
            "fix-tests",
            "Flaky orders suite",
            "Fix the flaky orders tests",
            LaunchMode.NewWorktree,
            WorktreeBase.Head,
            BeforeBranching.Pull,
            Fixtures.Noon));
    }

    [Fact]
    public void KeepBlankTextsForNoPromptAndNoDescription()
    {
        LaunchDraft draft = Planned(Request with { OpeningPromptText = string.Empty, DescriptionText = string.Empty }, folderExists: false).Draft(Id, Fixtures.Noon);

        draft.Prompt.ShouldBeEmpty();
        draft.Description.ShouldBeEmpty();
    }

    [Fact]
    public void ReadAnExistingWorktreeAsANewWorktree()
    {
        Planned(Request, folderExists: true).Draft(Id, Fixtures.Noon).Mode.ShouldBe(LaunchMode.NewWorktree);
    }

    [Fact]
    public void ReadTheCurrentBranchAsTheCurrentBranch()
    {
        LaunchDraft draft = Planned(Request with { Mode = LaunchMode.CurrentBranch }, folderExists: false).Draft(Id, Fixtures.Noon);

        draft.Mode.ShouldBe(LaunchMode.CurrentBranch);
        draft.Directory.ShouldBe(Repository.Path);
    }

    private static LaunchPlan Planned(LaunchRequest request, bool folderExists) =>
        LaunchPlanBuilder.Build(request, WorktreeRoot, _ => folderExists).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;
}
