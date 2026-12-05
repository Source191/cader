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

        // Each announcement waits until it is taken, while the UI thread takes in a tight loop: one cleared between
        // Take's read and its clear is never taken, so the announcer stops at the first it waited for in vain.
        Task announcing = Task.Run(() =>
        {
            foreach (StatusMessage message in said)
            {
                announcements.Announce(message);
                if (!SpinWait.SpinUntil(() => ReferenceEquals(taken, message), TimeSpan.FromMilliseconds(500)))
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
        }

        await announcing;
        lost.ShouldBe(0);
    }

    private volatile StatusMessage taken = StatusMessage.None;
}