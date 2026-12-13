using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application.Launch;

public sealed class HereCommandShould
{
    private const string Directory = @"C:\repos\Northwind.Orders";

    [Fact]
    public void StartInTheCurrentFolderOnItsBranchNamedAfterTheFolderByDefault()
    {
        LaunchPlan plan = HereCommand.Plan(Directory, new HereName.FolderName(), description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Directory.Value.ShouldBe(Directory);
        plan.Name.Value.ShouldBe("Northwind.Orders");
        plan.Place.ShouldBe(new LaunchPlace.CurrentBranch());
        plan.Repository.ShouldBe(new RepositoryChoice("Northwind.Orders", FolderPath.From(Directory), IsRepository: false));
    }

    [Fact]
    public void NameASessionStartedAtADriveRoot()
    {
        LaunchPlan plan = HereCommand.Plan(@"D:\", new HereName.FolderName(), description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Name.Value.ShouldBe("D drive");
    }

    [Fact]
    public void NeverPlanAFetchOrAPull()
    {
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.BeforeBranching.ShouldBe(BeforeBranching.None);
    }

    [Fact]
    public void TakeAName()
    {
        LaunchPlan plan = HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Name.Value.ShouldBe("fix-tests");
    }

    [Fact]
    public void WorkInAFolderThatIsNotARepository()
    {
        LaunchPlan plan = HereCommand.Plan(@"C:\notes", new HereName.FolderName(), description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;

        plan.Repository.IsRepository.ShouldBeFalse();
        plan.Name.Value.ShouldBe("notes");
    }

    [Fact]
    public void RefuseABadNameAsAFact()
    {
        HereCommand.Plan(Directory, new HereName.Typed(""), description: string.Empty).ShouldBe(new LaunchPlanResult.Refused(new LaunchProblem.InvalidName(NameProblem.Missing)));
    }

    [Fact]
    public void PlanATypedNameWithoutTheBlanksAroundIt()
    {
        HereCommand.Plan(Directory, new HereName.Typed(" fix-login"), description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Name.Value.ShouldBe("fix-login");
    }

    [Fact]
    public void PlanTheDescriptionGivenOrNone()
    {
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), " Flaky orders suite ").ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Description
            .ShouldBe(new OptionalDescription.Given(SessionDescription.From("Flaky orders suite")));
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), " ").ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Description.ShouldBe(new OptionalDescription.None());
    }

    [Fact]
    public void RefuseADescriptionTheWizardWouldRefuse()
    {
        HereCommand.Plan(Directory, new HereName.Typed("fix-tests"), new string('x', 500)).ShouldBeOfType<LaunchPlanResult.Refused>().Problem.ShouldBeOfType<LaunchProblem.InvalidDescription>();
    }

    [Fact]
    public void PlanANameWithASemicolonOrDoubleQuote()

    {
        HereCommand.Plan(Directory, new HereName.Typed("a;b"), description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Name.Value.ShouldBe("a;b");
        HereCommand.Plan(Directory, new HereName.Typed("say \"hi\""), description: string.Empty).ShouldBeOfType<LaunchPlanResult.Planned>().Plan.Name.Value.ShouldBe("say \"hi\"");
    }
}