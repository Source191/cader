using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.TestDoubles;

public sealed class FakeFoldersShould
{
    [Theory]
    [InlineData(@"C:\")]
    [InlineData("C:")]
    [InlineData(@"\\server\share\")]
    [InlineData(@"repos\Northwind.Orders")]
    public void RefuseToDeleteARootOrARelativePath(string path)
    {
        FakeFolders folders = new FakeFolders().WithDirectory(@"C:\repos\Northwind.Orders");

        Should.Throw<IOException>(() => folders.DeleteTree(path));

        folders.DirectoryExists(@"C:\repos\Northwind.Orders").ShouldBeTrue();
    }

    [Fact]
    public void ThrowForAnUndeclaredFolder()
    {
        FakeFolders folders = new();

        Should.Throw<DirectoryNotFoundException>(() => folders.Directories(@"C:\repos").ToList());
        Should.Throw<DirectoryNotFoundException>(() => folders.Files(@"C:\repos").ToList());
        Should.Throw<DirectoryNotFoundException>(() => folders.IsEmpty(@"C:\repos"));
        folders.FilesIn(@"C:\repos").ShouldBeEmpty();
    }

    [Fact]
    public void ThrowForAMissingFile()
    {
        FakeFolders folders = new FakeFolders().WithDirectory(@"C:\repos");

        Should.Throw<FileNotFoundException>(() => folders.Lines(@"C:\repos\missing.txt").ToList());
    }

    [Fact]
    public void ReadNoLinesFromAnEmptyFile()
    {
        FakeFolders folders = new FakeFolders().WithFile(@"C:\repos\empty.txt").WithFile(@"C:\repos\two.txt", "first\nsecond");

        folders.Lines(@"C:\repos\empty.txt").ShouldBeEmpty("as File.ReadLines reads an empty file");
        folders.Lines(@"C:\repos\two.txt").ShouldBe(["first", "second"]);
    }
}