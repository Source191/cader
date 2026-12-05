using Source191.Cader.Application;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>Which releases a copy follows: a script install the channel its install recorded, a local build none.</summary>
public sealed class UpdateChannelsShould
{
    private const string Program = @"C:\Users\me\AppData\Local\Programs\Cader";
    private const string Marker = Program + @"\update-channel.txt";

    [Theory]
    [InlineData("preview")]
    [InlineData("preview\r")]
    [InlineData(" Preview \nstable")]
    public void FollowPreviewsWhenTheScriptInstallRecordedThem(string marker)
    {
        Of(InstallKind.Script, new FakeFolders().WithFile(Marker, marker)).ShouldBe(UpdateChannel.Preview);
    }

    [Theory]
    [InlineData("stable")]
    [InlineData("")]
    [InlineData("previews")]
    public void FollowStableReleasesForAnyOtherMarker(string marker)
    {
        Of(InstallKind.Script, new FakeFolders().WithFile(Marker, marker)).ShouldBe(UpdateChannel.Stable);
    }

    [Fact]
    public void FollowStableReleasesWithNoMarker()
    {
        Of(InstallKind.Script, new FakeFolders().WithDirectory(Program)).ShouldBe(UpdateChannel.Stable);
    }

    [Theory]
    [InlineData(InstallKind.Winget)]
    [InlineData(InstallKind.ByHand)]
    public void FollowStableReleasesForAnotherKindWhateverItsFolderHolds(InstallKind kind)
    {
        Of(kind, new FakeFolders().WithFile(Marker, "preview")).ShouldBe(UpdateChannel.Stable);
    }

    [Fact]
    public void FollowNoReleasesForALocalBuild()
    {
        Of(InstallKind.LocalBuild, new FakeFolders().WithFile(Marker, "preview")).ShouldBe(UpdateChannel.Local);
    }

    private static UpdateChannel Of(InstallKind kind, FakeFolders folders) => UpdateChannels.Of(kind, FolderPath.From(Program), folders);

    [Fact]
    public void FollowStableReleasesWhenTheMarkerCannotBeRead()
    {
        Of(InstallKind.Script, new FakeFolders().WithFile(Marker, "preview").Refusing(Marker)).ShouldBe(UpdateChannel.Stable);
    }
}