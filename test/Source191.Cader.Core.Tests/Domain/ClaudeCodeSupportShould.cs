using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class ClaudeCodeSupportShould
{
    [Fact]
    public void AnswerUnknownWhenNothingWasRead()
    {
        ClaudeCodeSupport.Check(new ClaudeVersionReport.NotRead()).ShouldBe(new ClaudeCodeVersion.Unknown());
    }

    [Theory]
    [InlineData("2.1.302")]
    [InlineData("2.1.308")]
    [InlineData("2.1.309-beta.1")]
    public void AnswerBelowMinimumForAnOlderVersion(string version)
    {
        ClaudeCodeSupport.Check(new ClaudeVersionReport.Printed(version)).ShouldBe(new ClaudeCodeVersion.BelowMinimum(ReleaseVersions.Version(version), ReleaseVersions.Version("2.1.309")));
    }

    [Theory]
    [InlineData("2.1.309")]
    [InlineData("2.1.310")]
    public void AnswerReportedAtOrAboveTheMinimum(string version)
    {
        ClaudeCodeSupport.Check(new ClaudeVersionReport.Printed(version)).ShouldBe(new ClaudeCodeVersion.Reported(version));
    }

    [Fact]
    public void AnswerReportedForAVersionItCannotRead()
    {
        ClaudeCodeSupport.Check(new ClaudeVersionReport.Printed("2.1")).ShouldBe(new ClaudeCodeVersion.Reported("2.1"));
    }
}