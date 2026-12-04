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
}
