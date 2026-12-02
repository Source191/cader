using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application.Launch;

public sealed class HereCommandShould
{
    private const string Directory = @"C:\repos\Northwind.Orders";

    [Fact]
    public void StartInTheCurrentFolderOnItsBranchNamedAfterTheFolderByDefault()
    {
        LaunchPlan plan = HereCommand.Plan(Directory, new HereName.FolderName(), prompt: string.Empty, description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Directory.Value.ShouldBe(Directory);
        plan.Name.Value.ShouldBe("Northwind.Orders");
        plan.Place.ShouldBe(new LaunchPlace.CurrentBranch());
        plan.OpeningPrompt.ShouldBe(new OpeningPrompt.None());
        plan.Repository.ShouldBe(new RepositoryChoice("Northwind.Orders", FolderPath.From(Directory), IsRepository: false));
    }

    [Fact]
    public void NeverPlanAFetchOrAPull()
    {
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), prompt: string.Empty, description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.BeforeBranching.ShouldBe(BeforeBranching.None);
    }

    [Fact]
    public void TakeANameAndAnOpeningPrompt()
    {
        LaunchPlan plan = HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), "Fix the failing tests", description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Name.Value.ShouldBe("fix-tests");
        plan.OpeningPrompt.ShouldBe(new OpeningPrompt.Text("Fix the failing tests"));
    }

    [Fact]
    public void WorkInAFolderThatIsNotARepository()
    {
        LaunchPlan plan = HereCommand.Plan(@"C:\notes", new HereName.FolderName(), prompt: string.Empty, description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Repository.IsRepository.ShouldBeFalse();
        plan.Name.Value.ShouldBe("notes");
    }

    [Fact]
    public void PlanWithAnEmptyOrATypedPrompt()
    {
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), string.Empty, description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.OpeningPrompt.ShouldBe(new OpeningPrompt.None());
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), " Fix it ", description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.OpeningPrompt.ShouldBe(new OpeningPrompt.Text("Fix it"));
    }

    [Fact]
    public void RefuseABadNameAsAFact()
    {
        HereCommand.Plan(Directory, new HereName.Typed(""), prompt: string.Empty, description: string.Empty).ShouldBe(new LaunchPlanResult.Refused(new LaunchProblem.InvalidName(NameProblem.Missing)));
    }

    [Fact]
    public void RefuseADashLedPromptAsAFact()
    {
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), "-fix the tests", description: string.Empty).ShouldBe(new LaunchPlanResult.Refused(new LaunchProblem.PromptLooksLikeAnOption()));
    }

    [Fact]
    public void PlanATypedNameWithoutTheBlanksAroundIt()
    {
        HereCommand.Plan(Directory, new HereName.Typed(" fix-login"), prompt: string.Empty, description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Name.Value.ShouldBe("fix-login");
    }

    [Fact]
    public void PlanTheDescriptionGivenOrNone()
    {
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), string.Empty, " Flaky orders suite ").ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Description
            .ShouldBe(new OptionalDescription.Given(SessionDescription.From("Flaky orders suite")));
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), string.Empty, " ").ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Description.ShouldBe(new OptionalDescription.None());
    }

    [Fact]
    public void RefuseADescriptionTheWizardWouldRefuse()
    {
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), string.Empty, new string('x', 500)).ShouldBeOfType<LaunchPlanResult.Refused>().Problem.ShouldBeOfType<LaunchProblem.InvalidDescription>();
    }

    [Fact]
    public void PlanANameWithASemicolonOrDoubleQuote()

    {
        HereCommand.Plan(Directory, new HereName.Typed("a;b"), prompt: string.Empty, description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Name.Value.ShouldBe("a;b");
        HereCommand.Plan(Directory, new HereName.Typed("say \"hi\""), prompt: string.Empty, description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Name.Value.ShouldBe("say \"hi\"");
    }
}