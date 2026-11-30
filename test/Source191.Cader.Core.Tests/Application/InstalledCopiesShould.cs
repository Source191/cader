using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class InstalledCopiesShould
{
    private const string LocalAppData = @"C:\Users\me\AppData\Local";
    private const string ProgramFiles = @"C:\Program Files";
    private const string Script = LocalAppData + @"\Programs\Cader";
    private const string UserPackage = LocalAppData + @"\Microsoft\WinGet\Packages\Source191.Cader_Microsoft.Winget.Source_8wekyb3d8bbwe";
    private const string MachinePackage = ProgramFiles + @"\WinGet\Packages\Source191.Cader_Microsoft.Winget.Source_8wekyb3d8bbwe";
    private const string Local = LocalAppData + @"\Cader\local";

    private readonly FakeFolders folders = new();

    [Fact]
    public void NameTheRunningCopyAloneWhenThereIsNoOther()
    {
        WithCopies(Script);

        Read(Script, []).ShouldBe(new SetupState.ThisCopy(InstallKind.Script, UpdateChannel.Preview, FolderPath.From(Script), []));
    }

    [Fact]
    public void FindTheOtherCopiesInTheirPlacesAndOnThePathEachOnce()
    {
        WithCopies(Script, UserPackage, MachinePackage, Local, @"D:\Tools\Cader", LocalAppData + @"\Microsoft\WinGet\Links", ProgramFiles + @"\WinGet\Links");

        SetupState.ThisCopy read = Read(Script, [Script + @"\", LocalAppData + @"\Microsoft\WinGet\Links", ProgramFiles + @"\WinGet\Links", @"D:\Tools\Cader", @"d:\tools\cader", UserPackage, "not a folder"]);

        read.Others.Select(other => other.Value).ShouldBe([UserPackage, MachinePackage, Local, @"D:\Tools\Cader"]);
    }

    [Fact]
    public void NameTheScriptsCopyFromAWingetOne()
    {
        WithCopies(Script, UserPackage);

        Read(UserPackage, []).Others.Select(other => other.Value).ShouldBe([Script]);
    }

    [Fact]
    public void TakeAPlaceWithoutTheProgramForNoCopy()
    {
        folders.WithDirectory(Local).WithDirectory(LocalAppData + @"\Microsoft\WinGet\Packages\Northwind.Tool_winget").WithDirectory(UserPackage);

        Read(Script, [@"C:\Windows\System32"]).Others.ShouldBeEmpty();
    }

    [Fact]
    public void CompareByEveryFact()
    {
        SetupState.ThisCopy one = new(InstallKind.Script, UpdateChannel.Stable, FolderPath.From(Script), [FolderPath.From(Local)]);

        one.ShouldBe(one with { Others = [FolderPath.From(Local)] });
        one.GetHashCode().ShouldBe((one with { Others = [FolderPath.From(Local)] }).GetHashCode());
        one.ShouldNotBe(one with { Others = [] });
        one.ShouldNotBe(one with { Kind = InstallKind.Winget });
        one.ShouldNotBe(one with { Channel = UpdateChannel.Preview });
        one.ShouldNotBe(one with { Program = FolderPath.From(Local) });
    }

    private void WithCopies(params string[] places) => Array.ForEach(places, place => folders.WithFile(Path.Combine(place, "cader.exe")));

    private SetupState.ThisCopy Read(string program, string[] path) =>
        new InstalledCopies(FolderPath.From(program), InstallKind.Script, UpdateChannel.Preview, FolderPath.From(LocalAppData), FolderPath.From(ProgramFiles), path, folders).Read();
}