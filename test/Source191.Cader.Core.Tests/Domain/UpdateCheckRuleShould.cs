using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class UpdateCheckRuleShould
{
    private static readonly DateTimeOffset Now = new(2026, 10, 25, 12, 0, 0, TimeSpan.Zero);
    private static readonly ToolVersion Release = new("0.9.0");
    private static readonly ToolVersion Preview = new("0.10.0-preview.3");

    [Fact]
    public void CheckWhenNeverCheckedOrADayOld()
    {
        UpdateCheckRule.ShouldCheck(Release, UpdateChannel.Stable, enabled: true).ShouldBeTrue();
        UpdateCheckRule.ShouldCheck(Release, UpdateChannel.Stable, enabled: true, Now.AddHours(-24), Now).ShouldBeTrue();
        UpdateCheckRule.ShouldCheck(Release, UpdateChannel.Stable, enabled: true, Now.AddDays(-3), Now).ShouldBeTrue();
    }

    [Fact]
    public void CheckWhenTheClockMovedBackSinceTheLastCheck()
    {
        UpdateCheckRule.ShouldCheck(Release, UpdateChannel.Stable, enabled: true, Now.AddHours(2), Now).ShouldBeTrue();
    }

    [Theory]
    [InlineData(-1440, true)]
    [InlineData(-5, true)]
    [InlineData(-4, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void AskAgainAfterFiveMinutesOrWhenTheClockMovedBack(int minutes, bool asks)
    {
        UpdateCheckRule.ShouldAsk(Release, UpdateChannel.Stable, enabled: true, Now.AddMinutes(minutes), Now).ShouldBe(asks);
    }

    [Fact]
    public void NeverAskWhenOffOrForACopyThatFollowsNoReleases()
    {
        UpdateCheckRule.ShouldAsk(Release, UpdateChannel.Stable, enabled: false, Now.AddDays(-1), Now).ShouldBeFalse();
        UpdateCheckRule.ShouldAsk(Release, UpdateChannel.Local, enabled: true, Now.AddDays(-1), Now).ShouldBeFalse();
        UpdateCheckRule.ShouldAsk(Preview, UpdateChannel.Stable, enabled: true, Now.AddDays(-1), Now).ShouldBeFalse();
    }

    [Fact]
    public void NotCheckWithinADay()
    {
        UpdateCheckRule.ShouldCheck(Release, UpdateChannel.Stable, enabled: true, Now.AddHours(-23).AddMinutes(-59), Now).ShouldBeFalse();
        UpdateCheckRule.ShouldCheck(Release, UpdateChannel.Stable, enabled: true, Now, Now).ShouldBeFalse();
    }

    [Theory]
    [InlineData("0.10.0-local")]
    [InlineData("0.4.10-ci.12")]
    [InlineData("unknown")]
    public void NeverCheckAPrereleaseOrAnUnknownVersionOnTheStableChannel(string running)
    {
        UpdateCheckRule.ShouldCheck(new ToolVersion(running), UpdateChannel.Stable, enabled: true).ShouldBeFalse();
        UpdateCheckRule.ShouldCheck(new ToolVersion(running), UpdateChannel.Stable, enabled: true, Now.AddDays(-3), Now).ShouldBeFalse();
    }

    [Fact]
    public void CheckAPrereleaseOnThePreviewChannel()
    {
        UpdateCheckRule.ShouldCheck(Preview, UpdateChannel.Preview, enabled: true).ShouldBeTrue();
        UpdateCheckRule.ShouldCheck(Preview, UpdateChannel.Preview, enabled: true, Now.AddDays(-1), Now).ShouldBeTrue();
        UpdateCheckRule.ShouldCheck(new ToolVersion("unknown"), UpdateChannel.Preview, enabled: true).ShouldBeFalse();
    }

    [Fact]
    public void NeverCheckALocalBuild()
    {
        UpdateCheckRule.ShouldCheck(Release, UpdateChannel.Local, enabled: true).ShouldBeFalse();
        UpdateCheckRule.ShouldCheck(Release, UpdateChannel.Local, enabled: true, Now.AddDays(-3), Now).ShouldBeFalse();
    }

    [Fact]
    public void NeverCheckWhenTurnedOff()
    {
        UpdateCheckRule.ShouldCheck(Release, UpdateChannel.Stable, enabled: false).ShouldBeFalse();
        UpdateCheckRule.ShouldCheck(Release, UpdateChannel.Stable, enabled: false, Now.AddDays(-3), Now).ShouldBeFalse();
        UpdateCheckRule.ShouldCheck(Preview, UpdateChannel.Preview, enabled: false).ShouldBeFalse();
    }

    [Fact]
    public void TakeTheNewestRelease()
    {
        UpdateCheckRule.Newest(["0.7.2", "0.10.0", "0.9.0", "0.11.0-rc.1", "not a version"], UpdateChannel.Stable).ShouldBe(new NewestRelease.Found(ReleaseVersions.Version("0.10.0")));
    }

    [Fact]
    public void TakeTheNewestPrereleaseOnThePreviewChannel()
    {
        UpdateCheckRule.Newest(["0.7.2", "0.10.0", "0.11.0-rc.1", "not a version"], UpdateChannel.Preview).ShouldBe(new NewestRelease.Found(ReleaseVersions.Version("0.11.0-rc.1")));
    }

    [Fact]
    public void ChooseTheHighestPreviewWhateverTheOrder()
    {
        UpdateCheckRule.Newest(["0.27.0-preview.9", "0.27.0-preview.3", "0.27.0-preview.15", "0.27.0-preview.10", "0.26.0"], UpdateChannel.Preview).ShouldBe(new NewestRelease.Found(ReleaseVersions.Version("0.27.0-preview.15")));
    }

    [Fact]
    public void FindNoNewestReleaseAmongPrereleasesAndNoise()
    {
        UpdateCheckRule.Newest(["0.11.0-rc.1", "rubbish"], UpdateChannel.Stable).ShouldBe(new NewestRelease.None());
        UpdateCheckRule.Newest([], UpdateChannel.Stable).ShouldBe(new NewestRelease.None());
        UpdateCheckRule.Newest(["0.11.0"], UpdateChannel.Local).ShouldBe(new NewestRelease.None());
    }

    [Fact]
    public void OfferOnlyAHigherRelease()
    {
        UpdateCheckRule.Offer(Release, UpdateChannel.Stable, enabled: true, NewestRelease.Recorded("0.10.0")).ShouldBe(new UpdateStatus.Available(ReleaseVersions.Version("0.9.0"), ReleaseVersions.Version("0.10.0")));
        UpdateCheckRule.Offer(Release, UpdateChannel.Stable, enabled: true, NewestRelease.Recorded("0.9.0")).ShouldBe(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.9.0")));
        UpdateCheckRule.Offer(Release, UpdateChannel.Stable, enabled: true, NewestRelease.Recorded("0.8.0")).ShouldBe(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.9.0")));
        UpdateCheckRule.Offer(Release, UpdateChannel.Stable, enabled: true, new NewestRelease.None()).ShouldBe(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.9.0")));
        UpdateCheckRule.Offer(Release, UpdateChannel.Stable, enabled: true, NewestRelease.Recorded("rubbish")).ShouldBe(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.9.0")));
    }

    [Fact]
    public void NeverOfferAPrereleaseOnTheStableChannel()
    {
        UpdateCheckRule.Offer(Release, UpdateChannel.Stable, enabled: true, NewestRelease.Recorded("0.10.0-preview.1")).ShouldBe(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.9.0")));
    }

    [Fact]
    public void OfferAHigherPrereleaseOrReleaseOnThePreviewChannel()
    {
        UpdateCheckRule.Offer(Preview, UpdateChannel.Preview, enabled: true, NewestRelease.Recorded("0.10.0-preview.4")).ShouldBe(new UpdateStatus.Available(ReleaseVersions.Version("0.10.0-preview.3"), ReleaseVersions.Version("0.10.0-preview.4")));
        UpdateCheckRule.Offer(Preview, UpdateChannel.Preview, enabled: true, NewestRelease.Recorded("0.10.0")).ShouldBe(new UpdateStatus.Available(ReleaseVersions.Version("0.10.0-preview.3"), ReleaseVersions.Version("0.10.0")));
        UpdateCheckRule.Offer(Preview, UpdateChannel.Preview, enabled: true, NewestRelease.Recorded("0.10.0-preview.3")).ShouldBe(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.10.0-preview.3")));
    }

    [Fact]
    public void OfferNothingWhenTurnedOffOrForAPrerelease()
    {
        UpdateCheckRule.Offer(Release, UpdateChannel.Stable, enabled: false, NewestRelease.Recorded("0.10.0")).ShouldBe(new UpdateStatus.Off());
        UpdateCheckRule.Offer(new ToolVersion("0.9.0-local"), UpdateChannel.Stable, enabled: true, NewestRelease.Recorded("0.10.0")).ShouldBe(new UpdateStatus.Off());
        UpdateCheckRule.Offer(new ToolVersion("unknown"), UpdateChannel.Stable, enabled: true, NewestRelease.Recorded("0.10.0")).ShouldBe(new UpdateStatus.Off());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SayALocalBuildWhateverTheSetting(bool enabled)
    {
        UpdateCheckRule.Offer(Release, UpdateChannel.Local, enabled, NewestRelease.Recorded("0.10.0")).ShouldBe(new UpdateStatus.LocalBuild());
    }
}