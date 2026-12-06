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
        folders.FilesIn(@"C:\repos").ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnswerNotEmptyForAMissingOrRefusedFolder(bool refused)
    {
        FakeFolders folders = refused ? new FakeFolders().WithDirectory(@"C:\repos\Northwind.Orders-fix-123").Refusing(@"C:\repos\Northwind.Orders-fix-123") : new FakeFolders().WithDirectory(@"C:\repos");

        folders.IsEmpty(@"C:\repos\Northwind.Orders-fix-123").ShouldBeFalse();
    }

    [Fact]
    public void AnswerEmptyForADeclaredFolderThatHoldsNothing()
    {
        FakeFolders folders = new FakeFolders().WithDirectory(@"C:\repos\Northwind.Orders-fix-123");

        folders.IsEmpty(@"C:\repos\Northwind.Orders-fix-123").ShouldBeTrue();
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

    [Theory]
    [InlineData("first\nsecond\n")]
    [InlineData("first\r\nsecond\r\n")]
    [InlineData("first\r\nsecond")]
    public void ReadLinesAsFileReadLinesDoes(string contents)
    {
        FakeFolders folders = new FakeFolders().WithFile(@"C:\repos\two.txt", contents);

        folders.Lines(@"C:\repos\two.txt").ShouldBe(["first", "second"]);
    }

    [Fact]
    public void RefuseToListTheFilesOfARefusedFolder()
    {
        FakeFolders folders = new FakeFolders().WithFile(@"C:\repos\Northwind.Orders\Northwind.Orders.slnx").Refusing(@"C:\repos\Northwind.Orders");

        Should.Throw<UnauthorizedAccessException>(() => folders.FilesIn(@"C:\repos\Northwind.Orders").ToList());
    }
}