using Source191.Cader.Application.Diagnostics;

namespace Source191.Cader.Core.Tests.Application.Diagnostics;

public sealed class ClaudeVersionShould
{
    [Theory]
    [InlineData("2.1.310", 2, 1, 310)]
    [InlineData("2.2.0-beta.1", 2, 2, 0)]
    [InlineData("2.2.1+build.7", 2, 2, 1)]
    public void ReadAVersion(string text, int major, int minor, int build)
    {
        ClaudeVersion.TryParse(text, out Version? version).ShouldBeTrue();

        version.ShouldBe(new Version(major, minor, build));
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("")]
    [InlineData(null)]
    public void RefuseTextThatIsNotAVersion(string? text)
    {
        ClaudeVersion.TryParse(text, out Version? version).ShouldBeFalse();

        version.ShouldBeNull();
    }
}