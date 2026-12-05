using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application.Launch;

public sealed class LaunchStepsShould
{
    private static readonly SessionName Name = SessionName.From("fix-123");
    private static readonly RemoteBranch OriginMain = RemoteBranch.From("origin/main");

    [Fact]
    public void CountFourStepsForAFetchedNewWorktree()
    {
        LaunchSteps fetched = LaunchSteps.ForNewWorktree(Name, OriginMain, BeforeBranching.Fetch);
        LaunchSteps pulled = LaunchSteps.ForNewWorktree(Name, OriginMain, BeforeBranching.Pull);

        fetched.Step(LaunchStage.Fetching).ShouldBe(new LaunchStep(Name, LaunchStage.Fetching, 1, 4, new LaunchBase.Remote(OriginMain)));
        pulled.Step(LaunchStage.Pulling).ShouldBe(new LaunchStep(Name, LaunchStage.Pulling, 1, 4, new LaunchBase.Remote(OriginMain)));
        pulled.Step(LaunchStage.OpeningTab).Number.ShouldBe(4);
    }

    [Fact]
    public void CountThreeWithoutAnUpdate()
    {
        LaunchSteps nothing = LaunchSteps.ForNewWorktree(Name, OriginMain, BeforeBranching.None);
        LaunchSteps fromHead = LaunchSteps.ForNewWorktree(Name);

        nothing.Step(LaunchStage.CreatingWorktree).ShouldBe(new LaunchStep(Name, LaunchStage.CreatingWorktree, 1, 3, new LaunchBase.Remote(OriginMain)));
        fromHead.Step(LaunchStage.CreatingWorktree).ShouldBe(new LaunchStep(Name, LaunchStage.CreatingWorktree, 1, 3, new LaunchBase.None()));
        fromHead.Step(LaunchStage.OpeningTab).Number.ShouldBe(3);
    }

    [Fact]
    public void CountTwoWithoutANewWorktree()
    {
        LaunchSteps existing = LaunchSteps.WithoutANewWorktree(Name);

        existing.Step(LaunchStage.StartingClaude).ShouldBe(new LaunchStep(Name, LaunchStage.StartingClaude, 1, 2, new LaunchBase.None()));
        existing.Step(LaunchStage.OpeningTab).ShouldBe(new LaunchStep(Name, LaunchStage.OpeningTab, 2, 2, new LaunchBase.None()));
    }

    [Fact]
    public void NumberEachStageInOrder()
    {
        LaunchSteps steps = LaunchSteps.ForNewWorktree(Name, OriginMain, BeforeBranching.Fetch);

        LaunchStage[] stages = [LaunchStage.Fetching, LaunchStage.CreatingWorktree, LaunchStage.StartingClaude, LaunchStage.OpeningTab];
        stages.Select(stage => steps.Step(stage).Number).ShouldBe([1, 2, 3, 4]);
        Should.Throw<ArgumentException>(() => steps.Step(LaunchStage.Pulling)).ShouldSatisfyAllConditions(
            refusal => refusal.ParamName.ShouldBe("stage"),
            refusal => refusal.Message.ShouldStartWith("This launch runs no Pulling step."));
    }

    [Fact]
    public void NumberOpeningTheTabRightAfterStartingClaude()
    {
        LaunchSteps[] launches =
        [
            LaunchSteps.ForNewWorktree(Name, OriginMain, BeforeBranching.Fetch),
            LaunchSteps.ForNewWorktree(Name, OriginMain, BeforeBranching.None),
            LaunchSteps.ForNewWorktree(Name),
            LaunchSteps.WithoutANewWorktree(Name),
        ];

        launches.Select(steps => steps.Step(LaunchStage.OpeningTab).Number - steps.Step(LaunchStage.StartingClaude).Number).ShouldBe([1, 1, 1, 1], "opening the tab follows starting Claude Code");
    }
}