using Source191.Cader.Application.Actions;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class SessionTabsShould
{
    private static readonly Session.Background Session = SessionTestData.Job(SessionTestData.Worktree);

    private readonly InMemoryState store = new();
    private readonly FakeProcessRegistry processes = new FakeProcessRegistry().Running(4000, Fixtures.Noon.AddMinutes(-5)).Running(4100, Fixtures.Noon.AddMinutes(-2));

    private SessionTabs Tabs => new(store, processes);

    [Fact]
    public async Task EndEveryLiveShellAndForgetTheRegistrations()
    {
        await store.WriteTabAsync(Registration(Session.SessionId, Fixtures.Noon.AddMinutes(-6)).ClaimedBy(4000, Fixtures.Noon.AddMinutes(-5)));
        await store.WriteTabAsync(Registration(Session.SessionId, Fixtures.Noon.AddMinutes(-3)).ClaimedBy(4100, Fixtures.Noon.AddMinutes(-2)));

        TabClosure closure = await Tabs.CloseAsync(Session);

        closure.ShouldBe(TabClosure.Closed);
        processes.EndedCleanly.ShouldBe([4000, 4100], ignoreOrder: true);
        (await store.ReadTabsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task ForgetAPendingRegistrationWithoutEndingAnything()
    {
        await store.WriteTabAsync(Registration(Session.SessionId, Fixtures.Noon.AddSeconds(-10)));

        TabClosure closure = await Tabs.CloseAsync(Session);

        closure.ShouldBe(TabClosure.NoTab);
        processes.EndedCleanly.ShouldBeEmpty();
        (await store.ReadTabsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task AnswerNoTabWhenThereIsNone()
    {
        TabRegistration another = Registration(SessionId.From("sess-2"), Fixtures.Noon.AddMinutes(-6)).ClaimedBy(4000, Fixtures.Noon.AddMinutes(-5));
        await store.WriteTabAsync(another);

        TabClosure closure = await Tabs.CloseAsync(Session);

        closure.ShouldBe(TabClosure.NoTab);
        processes.EndedCleanly.ShouldBeEmpty();
        (await store.ReadTabsAsync()).ShouldBe([another]);
    }

    [Fact]
    public async Task CloseAJobOwnedTab()
    {
        await store.WriteTabAsync(JobTab());

        TabClosure closure = await Tabs.CloseAsync(Session);

        closure.ShouldBe(TabClosure.Closed);
        processes.EndedCleanly.ShouldBe([4000]);
        (await store.ReadTabsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task CloseAJobOwnedTabHandedToItsSessionFirst()
    {
        await store.WriteTabAsync(JobTab());
        foreach (TabRegistration handed in new TabRegistrations(await store.ReadTabsAsync()).HandedOver([Session]))
        {
            await store.WriteTabAsync(handed);
        }

        TabClosure closure = await Tabs.CloseAsync(Session);

        closure.ShouldBe(TabClosure.Closed);
        processes.EndedCleanly.ShouldBe([4000]);
        (await store.ReadTabsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task LeaveOnlyAStaleTabWhenTheHandOverLandsAfterTheClose()
    {
        await store.WriteTabAsync(JobTab());
        IReadOnlyList<TabRegistration> readByTheRefresh = await store.ReadTabsAsync();

        TabClosure closure = await Tabs.CloseAsync(Session);
        foreach (TabRegistration handed in new TabRegistrations(readByTheRefresh).HandedOver([Session]))
        {
            await store.WriteTabAsync(handed);
        }

        closure.ShouldBe(TabClosure.Closed);
        processes.EndedCleanly.ShouldBe([4000]);
        new TabRegistrations(await store.ReadTabsAsync()).Live(Fixtures.Noon, processes).ShouldBeEmpty("the shell the written-back registration names has ended, so the next refresh removes it");
    }

    /// <summary>The tab the wizard opened for the session's job, claimed by shell 4000.</summary>
    private static TabRegistration JobTab() => TabRegistration.Pending(new TabOwner.ForJob(Session.JobId), TabPalette.Default[0], Fixtures.Noon.AddMinutes(-6)).ClaimedBy(4000, Fixtures.Noon.AddMinutes(-5));

    private static TabRegistration Registration(SessionId session, DateTimeOffset createdAt) => TabRegistration.Pending(new TabOwner.ForSession(session), TabPalette.Default[0], createdAt);
}