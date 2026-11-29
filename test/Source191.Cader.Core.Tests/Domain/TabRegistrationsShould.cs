using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class TabRegistrationsShould
{
    private static readonly DateTimeOffset Now = new(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);

    private static readonly SessionId NewSessionId = SessionId.From("1a4d2d86-8e87-44fe-a9f7-61d47d481ae3");

    private static readonly Session.Background Started = new(NewSessionId, JobId.From("1a4d2d86"), Listed.As("fix-123"), FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders-fix-123"), Now, DisplayState.Working, new JobProcess.Running(4242));

    [Fact]
    public void KeepTheRegistrationsOwnedByASession()
    {
        TabRegistration first = Registration(new TabOwner.ForSession(SessionId.From("sess-1")));
        TabRegistration other = Registration(new TabOwner.ForSession(SessionId.From("sess-2")));
        TabRegistration second = Registration(new TabOwner.ForSession(SessionId.From("sess-1")));
        TabRegistration own = Registration(TabOwner.Console);
        TabRegistrations registrations = new([first, other, second, own]);

        registrations.For(Started with { SessionId = SessionId.From("sess-1") }).ShouldBe([first, second]);
    }

    [Fact]
    public void FindABackgroundSessionsTabByItsJobId()
    {
        TabRegistration byJob = Registration(new TabOwner.ForJob(JobId.From("1a4d2d86")));
        TabRegistration otherJob = Registration(new TabOwner.ForJob(JobId.From("9f3c0b21")));
        TabRegistration bySession = Registration(new TabOwner.ForSession(NewSessionId));
        TabRegistrations registrations = new([byJob, otherJob, bySession]);

        registrations.For(Started).ShouldBe([byJob, bySession]);
    }

    [Fact]
    public void FindNoInteractiveSessionsTabByAJobId()
    {
        Session.Interactive terminal = new(NewSessionId, Listed.As("fix-123"), FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders"), Now, DisplayState.Idle, 5151);
        TabRegistration byJob = Registration(new TabOwner.ForJob(JobId.From("1a4d2d86")));
        TabRegistration bySession = Registration(new TabOwner.ForSession(NewSessionId));
        TabRegistrations registrations = new([byJob, bySession]);

        registrations.For(terminal).ShouldBe([bySession]);
    }

    [Fact]
    public void HandAClaimedJobsTabToItsSession()
    {
        TabRegistration claimed = Registration(new TabOwner.ForJob(JobId.From("1a4d2d86"))).ClaimedBy(4300, Now.AddSeconds(2));
        TabRegistration otherJob = Registration(new TabOwner.ForJob(JobId.From("9f3c0b21"))).ClaimedBy(4400, Now.AddSeconds(3));
        TabRegistration bySession = Registration(new TabOwner.ForSession(NewSessionId)).ClaimedBy(4500, Now.AddSeconds(4));
        TabRegistrations registrations = new([claimed, otherJob, bySession]);

        IReadOnlyList<TabRegistration> handed = registrations.HandedOver([Started]);

        handed.ShouldBe([new TabRegistration(claimed.Id, new TabOwner.ForSession(NewSessionId), claimed.Colour, claimed.CreatedAt, claimed.Claim)]);
    }

    [Fact]
    public void KeepAPendingJobsTabUntilItIsClaimed()
    {
        TabRegistrations registrations = new([Registration(new TabOwner.ForJob(JobId.From("1a4d2d86")))]);

        registrations.HandedOver([Started]).ShouldBeEmpty();
    }

    private static TabRegistration Registration(TabOwner owner) => TabRegistration.Pending(owner, TabPalette.Default[0], Now);
}
