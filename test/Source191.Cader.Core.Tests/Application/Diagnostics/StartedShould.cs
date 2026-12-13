using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application.Diagnostics;

public sealed class StartedShould
{
    private static readonly ToolVersion Tool = new("0.20.0");
    private static readonly Version Windows = new(10, 0, 26100, 0);
    private static readonly Version Runtime = new(10, 0, 1);

    [Fact]
    public void CarryTheVersionClaudeCodePrinted()
    {
        Started start = Started.From(Tool, new ClaudeVersionReport.Printed("2.1.310"), Windows, Runtime, 120, 36);

        start.ShouldBe(new Started(Tool, new Version(2, 1, 310), Windows, Runtime, 120, 36));
    }

    [Fact]
    public void CarryTheReleasePartOfAPrereleaseVersion()
    {
        Started start = Started.From(Tool, new ClaudeVersionReport.Printed("2.2.0-beta.1"), Windows, Runtime, 120, 36);

        start.ShouldBe(new Started(Tool, new Version(2, 2, 0), Windows, Runtime, 120, 36));
    }
    public static TheoryData<ClaudeVersionReport> Unread => [new ClaudeVersionReport.NotRead(), new ClaudeVersionReport.Printed("unknown")];

    [Theory]
    [MemberData(nameof(Unread))]
    public void CarryNoVersionWhenNoneWasRead(ClaudeVersionReport report)
    {
        Started start = Started.From(Tool, report, Windows, Runtime, 120, 36);

        start.ShouldBe(new Started(Tool, null, Windows, Runtime, 120, 36));
    }
}