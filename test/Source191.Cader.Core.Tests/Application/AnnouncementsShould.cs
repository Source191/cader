using Source191.Cader.Application;
using Source191.Cader.Application.Views;

namespace Source191.Cader.Core.Tests.Application;

public sealed class AnnouncementsShould
{
    [Fact]
    public void AnswerNothingBeforeAnythingIsAnnounced()
    {
        Announcements announcements = new();

        announcements.Take().ShouldBe(StatusMessage.None);
    }

    [Fact]
    public void AnswerWhatWasAnnouncedOnce()
    {
        Announcements announcements = new();
        announcements.Announce(new StatusMessage.NewerReleaseFound(ReleaseVersions.Version("0.26.0")));

        announcements.Take().ShouldBe(new StatusMessage.NewerReleaseFound(ReleaseVersions.Version("0.26.0")));
        announcements.Take().ShouldBe(StatusMessage.None);
    }

    [Fact]
    public void AnswerTheLastOfTwoAnnouncements()
    {
        Announcements announcements = new();
        announcements.Announce(new StatusMessage.NewerReleaseFound(ReleaseVersions.Version("0.26.0")));
        announcements.Announce(new StatusMessage.NewerReleaseFound(ReleaseVersions.Version("0.27.0")));

        announcements.Take().ShouldBe(new StatusMessage.NewerReleaseFound(ReleaseVersions.Version("0.27.0")));
    }

    [Fact]
    public async Task LoseNoAnnouncementMadeWhileTaking()
    {
        Announcements announcements = new();
        StatusMessage[] said = [.. Enumerable.Range(0, 2_000).Select(index => (StatusMessage)new StatusMessage.NewerReleaseFound(ReleaseVersions.Version($"0.{index}.0")))];
        int lost = 0;

        // The UI thread takes in a tight loop while each announcement waits to be taken. The second take to finish after
        // an announcement began after it, so it saw it unless an earlier take did: one still not taken by then was
        // cleared between a take's read and its clear, and the announcer stops there. No fixed wait decides it.
        Task announcing = Task.Run(() =>
        {
            foreach (StatusMessage message in said)
            {
                announcements.Announce(message);

                // A full fence, or the count could be read before the announcement is seen and counted too early.
                Interlocked.MemoryBarrier();
                int takesBefore = takes;
                SpinWait.SpinUntil(() => ReferenceEquals(taken, message) || takes >= takesBefore + 2);
                if (!ReferenceEquals(taken, message))
                {
                    lost++;
                    return;
                }
            }
        }, TestContext.Current.CancellationToken);
        while (!announcing.IsCompleted)
        {
            if (announcements.Take() is StatusMessage.NewerReleaseFound found)
            {
                taken = found;
            }

            takes++;
        }

        await announcing;
        lost.ShouldBe(0);
    }

    private volatile StatusMessage taken = StatusMessage.None;

    private volatile int takes;
}