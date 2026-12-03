using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Launch;

public sealed class LaunchDraftsShould
{
    private static readonly RepositoryChoice Orders = new("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders"), IsRepository: true);
    private static readonly RepositoryChoice Billing = new("Northwind.Billing", FolderPath.From(@"C:\repos\Northwind.Billing"), IsRepository: true);

    private readonly InMemoryState state = new();
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly DiagnosticLog log;

    public LaunchDraftsShould()
    {
        log = new DiagnosticLog(clock, []);
    }

    private LaunchDrafts Drafts => new(state, clock, log);

    [Fact]
    public async Task SaveThePlanAsADraft()
    {
        LaunchPlan plan = Plan(Orders, "fix-tests");

        SavedDraft saved = await Drafts.SaveAsync(plan);

        DraftId id = saved.ShouldBeOfType<SavedDraft.Saved>().Id;
        (await state.ReadDraftsAsync()).ShouldBe([plan.Draft(id, Fixtures.Noon)]);
    }

    [Fact]
    public async Task KeepOneDraftForEachFolder()
    {
        await Drafts.SaveAsync(Plan(Orders, "fix-tests"));
        await Drafts.SaveAsync(Plan(Billing, "fix-billing"));

        await Drafts.SaveAsync(Plan(Orders, "fix-orders"));

        (await state.ReadDraftsAsync()).Select(draft => draft.Name).ShouldBe(["fix-billing", "fix-orders"], ignoreOrder: true);
    }

    [Fact]
    public async Task ForgetTheDraftThePlanReplaces()
    {
        DraftId shown = await SavedIdAsync(Plan(Orders, "fix-tests"));

        await Drafts.SaveAsync(Plan(Billing, "fix-billing") with { ReplacesDraft = new PriorDraft.Shown(shown) });

        (await state.ReadDraftsAsync()).Select(draft => draft.Name).ShouldBe(["fix-billing"]);
    }

    [Fact]
    public async Task AnswerNotSavedAndLogNoTextWhenTheWriteIsRefused()
    {
        state.FailNextDraftWrite(new IOException(@"C:\Users\me\AppData\Local\Cader\launch-drafts is full"));

        SavedDraft saved = await Drafts.SaveAsync(Plan(Orders, "fix-tests"));

        saved.ShouldBe(new SavedDraft.NotSaved());
        Failed recorded = log.Snapshot().Select(timed => timed.Event).ShouldHaveSingleItem().ShouldBeOfType<Failed>();
        recorded.Site.ShouldBe(FailureSite.Effect);
        recorded.What.ShouldNotBeNull().ToString().ShouldBe(CodeName.For(typeof(LaunchDrafts)).ToString());
        recorded.Failure.ToString().ShouldNotContain("launch-drafts");
    }

    [Fact]
    public async Task OfferTheDraftsNewestFirst()
    {
        await Drafts.SaveAsync(Plan(Orders, "fix-tests"));
        clock.Advance(TimeSpan.FromMinutes(5));
        await Drafts.SaveAsync(Plan(Billing, "fix-billing"));

        (await Drafts.OfferedAsync()).Select(draft => draft.Name).ShouldBe(["fix-billing", "fix-tests"]);
    }

    [Fact]
    public async Task ForgetADraftSavedMoreThanThirtyDaysAgo()
    {
        await Drafts.SaveAsync(Plan(Orders, "fix-tests"));
        clock.Advance(TimeSpan.FromDays(1));
        await Drafts.SaveAsync(Plan(Billing, "fix-billing"));
        clock.Advance(TimeSpan.FromDays(30));

        (await Drafts.OfferedAsync()).Select(draft => draft.Name).ShouldBe(["fix-billing"]);
        (await state.ReadDraftsAsync()).Select(draft => draft.Name).ShouldBe(["fix-billing"]);
    }

    [Fact]
    public async Task OfferNoneAndLogNoTextWhenTheFolderCannotBeRead()
    {
        await Drafts.SaveAsync(Plan(Orders, "fix-tests"));
        state.FailNextDraftRead(new UnauthorizedAccessException(@"C:\Users\me\AppData\Local\Cader\launch-drafts is denied"));

        (await Drafts.OfferedAsync()).ShouldBeEmpty();
        Failed recorded = log.Snapshot().Select(timed => timed.Event).ShouldHaveSingleItem().ShouldBeOfType<Failed>();
        recorded.Failure.ToString().ShouldNotContain("launch-drafts");
    }

    [Fact]
    public async Task FindADraftByItsIdOrSayItIsGone()
    {
        DraftId id = await SavedIdAsync(Plan(Orders, "fix-tests"));

        (await Drafts.FindAsync(id)).ShouldBeOfType<DraftLookup.Found>().Draft.Name.ShouldBe("fix-tests");
        await Drafts.ForgetAsync(id);
        (await Drafts.FindAsync(id)).ShouldBe(new DraftLookup.Gone());
    }

    [Fact]
    public async Task LogAndCarryOnWhenADraftCannotBeForgotten()
    {
        DraftId id = await SavedIdAsync(Plan(Orders, "fix-tests"));
        state.FailNextDraftForget(new UnauthorizedAccessException("denied"));

        await Drafts.ForgetAsync(id);

        log.Snapshot().Select(timed => timed.Event).ShouldHaveSingleItem().ShouldBeOfType<Failed>();
    }

    private async Task<DraftId> SavedIdAsync(LaunchPlan plan) => (await Drafts.SaveAsync(plan)).ShouldBeOfType<SavedDraft.Saved>().Id;

    private static LaunchPlan Plan(RepositoryChoice repository, string name)
    {
        LaunchRequest request = new(repository, name, LaunchMode.CurrentBranch, WorktreeBase.RemoteDefault, "Fix the flaky tests", BeforeBranching.Fetch) { DescriptionText = "Flaky suite" };

        return LaunchPlanBuilder.Build(request, FolderPath.From(@"C:\Users\me\source\worktrees"), _ => false).ShouldBeOfType<LaunchPlanResult.Planned>().Plan;
    }
}