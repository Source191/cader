using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class NewestReleaseShould
{
    [Theory]
    [InlineData("0.10.0")]
    [InlineData("0.11.0-rc.1")]
    public void ReadARecordedVersionAsFound(string text)
    {
        NewestRelease.Recorded(text).ShouldBe(new NewestRelease.Found(ReleaseVersions.Version(text)));
    }

    [Fact]
    public void ReadTextThatIsNotAVersionAsUnreadable()
    {
        NewestRelease.Recorded("rubbish").ShouldBe(new NewestRelease.Unreadable("rubbish"));
    }
}
