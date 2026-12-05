using Source191.Cader.Adapters.Claude;
using Source191.Cader.Domain;

namespace Source191.Cader.Infrastructure.Tests;

public sealed class ClaudeTrustRecordsShould : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "test-trust-" + Guid.NewGuid().ToString("N"));

    public ClaudeTrustRecordsShould()
    {
        Directory.CreateDirectory(folder);
    }

    private string File => Path.Combine(folder, ".claude.json");

    [Fact]
    public async Task KeepOnlyTheProjectsWhoseTrustWasAccepted()
    {
        await WriteAsync("""
            {
              "oauthAccount": { "emailAddress": "me@northwind.example", "organizationName": "Northwind" },
              "numStartups": 12,
              "projects": {
                "C:/Users/me/source/repos/Northwind.Orders": { "allowedTools": [], "hasTrustDialogAccepted": true, "lastCost": 0.5 },
                "C:\\Users\\me\\source\\repos\\Northwind.Legacy": { "hasTrustDialogAccepted": true },
                "C:/Users/me/source/repos/Northwind.Billing": { "hasTrustDialogAccepted": false },
                "C:/Users/me/source/repos/Northwind.Agents": { "history": [ { "display": "hasTrustDialogAccepted" } ] }
              }
            }
            """);

        WorkspaceTrust trust = await new ClaudeTrustRecords(File).ReadAsync();

        trust.ShouldBeOfType<WorkspaceTrust.Known>().Trusted.ShouldBe([FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders"), FolderPath.From(@"C:\Users\me\source\repos\Northwind.Legacy")]);
    }

    [Fact]
    public async Task IgnoreATrustFlagOutsideTheProjects()
    {
        await WriteAsync("""
            {
              "hasTrustDialogAccepted": true,
              "other": { "C:/Users/me/source/repos/Northwind.Billing": { "hasTrustDialogAccepted": true } },
              "projects": { "C:/Users/me/source/repos/Northwind.Orders": { "hasTrustDialogAccepted": true, "nested": { "hasTrustDialogAccepted": true } } }
            }
            """);

        WorkspaceTrust trust = await new ClaudeTrustRecords(File).ReadAsync();

        trust.ShouldBeOfType<WorkspaceTrust.Known>().Trusted.ShouldBe([FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders")]);
    }

    [Fact]
    public async Task SkipAKeyThatIsNotAFullPath()
    {
        await WriteAsync("""{ "projects": { "repos/Northwind.Orders": { "hasTrustDialogAccepted": true }, "C:/Users/me/source/repos/Northwind.Billing": { "hasTrustDialogAccepted": true } } }""");

        WorkspaceTrust trust = await new ClaudeTrustRecords(File).ReadAsync();

        trust.ShouldBeOfType<WorkspaceTrust.Known>().Trusted.ShouldBe([FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing")]);
    }

    [Fact]
    public async Task KnowThatNothingIsTrustedWhenEveryFlagIsFalse()
    {
        await WriteAsync("""{ "projects": { "C:/Users/me/source/repos/Northwind.Billing": { "hasTrustDialogAccepted": false } } }""");

        WorkspaceTrust trust = await new ClaudeTrustRecords(File).ReadAsync();

        trust.ShouldBeOfType<WorkspaceTrust.Known>().Trusted.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("""{ "numStartups": 12 }""")]
    [InlineData("""{ "projects": {} }""")]
    [InlineData("""{ "projects": { "C:/Users/me/source/repos/Northwind.Orders": { "allowedTools": [] } } }""")]
    [InlineData("""[ { "projects": { "C:/Users/me/source/repos/Northwind.Orders": { "hasTrustDialogAccepted": true } } } ]""")]
    public async Task AnswerUnknownWhenTheFileHoldsNoTrustFlag(string json)
    {
        await WriteAsync(json);

        WorkspaceTrust trust = await new ClaudeTrustRecords(File).ReadAsync();

        trust.ShouldBe(new WorkspaceTrust.Unknown());
    }

    [Fact]
    public async Task AnswerUnknownWithNoFile()
    {
        WorkspaceTrust trust = await new ClaudeTrustRecords(File).ReadAsync();

        trust.ShouldBe(new WorkspaceTrust.Unknown());
    }

    [Theory]
    [InlineData("""{ "projects": { "C:/Users/me/source/repos/Northwind.Orders": { "hasTrustDialogAccepted": tru""")]
    [InlineData("not json")]
    public async Task SayAFileThatIsNotJsonIsInvalid(string json)
    {
        await WriteAsync(json);

        await Should.ThrowAsync<InvalidDataException>(() => new ClaudeTrustRecords(File).ReadAsync());
    }

    [Fact]
    public async Task ReadAFileClaudeCodeHoldsOpenForWriting()
    {
        await WriteAsync("""{ "projects": { "C:/Users/me/source/repos/Northwind.Orders": { "hasTrustDialogAccepted": true } } }""");
        await using FileStream held = new(File, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);

        WorkspaceTrust trust = await new ClaudeTrustRecords(File).ReadAsync();

        trust.ShouldBeOfType<WorkspaceTrust.Known>().Trusted.ShouldBe([FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders")]);
    }

    [Fact]
    public async Task SayAFileLockedAgainstReadingCannotBeRead()
    {
        await WriteAsync("""{ "projects": {} }""");
        await using FileStream locked = new(File, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        await Should.ThrowAsync<IOException>(() => new ClaudeTrustRecords(File).ReadAsync());
    }

    private Task WriteAsync(string json) => System.IO.File.WriteAllTextAsync(File, json, TestContext.Current.CancellationToken);

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }
}