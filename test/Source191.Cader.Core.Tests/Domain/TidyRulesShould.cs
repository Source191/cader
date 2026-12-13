using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class TidyRulesShould
{
    [Theory]
    [InlineData("bin/Debug/net11.0/app.dll", 0)]
    [InlineData("src/Northwind.Orders/obj/project.assets.json", 0)]
    [InlineData(".vs/Northwind.Orders/v17/.suo", 0)]
    [InlineData("test/TestResults/run.trx", 0)]
    [InlineData("src/BIN/app.dll", 0)]
    [InlineData(".env", 1)]
    [InlineData("appsettings.Development.json", 1)]
    [InlineData("binaries/notes.txt", 1)]
    [InlineData("src/robj.txt", 1)]
    public void CountOnlyIgnoredFilesOutsideBuildOutput(string ignored, int counted)
    {
        int outside = TidyRules.OutsideBuildOutput([ignored]);

        outside.ShouldBe(counted);
    }

    [Fact]
    public void CountEachIgnoredFileOutsideBuildOutput()
    {
        int outside = TidyRules.OutsideBuildOutput([".env", "bin/app.dll", "notes/todo.md"]);

        outside.ShouldBe(2);
    }

    [Fact]
    public void CountNothingWhenNothingIsIgnored()
    {
        int outside = TidyRules.OutsideBuildOutput([]);

        outside.ShouldBe(0);
    }
}
