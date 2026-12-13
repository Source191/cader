using Source191.Cader.Adapters.Processes;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>
/// A relative PATH entry would be searched against the folder the console was started from, which a cloned repository can
/// plant a program in, so only full paths are kept.
/// </summary>
public sealed class PathFoldersShould
{
    [Fact]
    public void KeepOnlyTheEntriesThatAreFullPaths()
    {
        PathFolders.From(@".;tools;;  ;C:\Program Files\Git\cmd").ShouldBe([@"C:\Program Files\Git\cmd"]);
    }

    [Fact]
    public void KeepNothingForAnUnsetPath()
    {
        PathFolders.From(null).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(@"\tools")]
    [InlineData(@"C:tools")]
    public void KeepNoRootOrDriveRelativeEntry(string entry)
    {
        PathFolders.From($@"{entry};C:\Program Files\Git\cmd").ShouldBe([@"C:\Program Files\Git\cmd"]);
    }
}