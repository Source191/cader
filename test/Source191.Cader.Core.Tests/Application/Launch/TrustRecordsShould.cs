using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Launch;

public sealed class TrustRecordsShould
{
    private const string Settings = @"C:\Users\me\.claude.json";

    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly DiagnosticLog log;

    public TrustRecordsShould()
    {
        log = new DiagnosticLog(clock, []);
    }

    [Fact]
    public async Task AnswerWhatClaudeCodeTrustsAndRecordNothing()
    {
        FakeClaudeTrust claude = new FakeClaudeTrust().Trusting(@"C:\Users\me\source\repos\Northwind.Orders");

        WorkspaceTrust trust = await new TrustRecords(claude, log).ReadAsync();

        trust.Marks(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing")).ShouldBeTrue();
        trust.Marks(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders")).ShouldBeFalse();
        log.Snapshot().ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Unreadable))]
    public async Task MarkNothingAndRecordOnlyTheFailuresTypeWhenTheRecordsCannotBeRead(Exception failure)
    {
        FakeClaudeTrust claude = new FakeClaudeTrust().Failing(failure);

        WorkspaceTrust trust = await new TrustRecords(claude, log).ReadAsync();

        trust.ShouldBe(new WorkspaceTrust.Unknown());
        TimedEvent recorded = log.Snapshot().ShouldHaveSingleItem();
        recorded.Event.ShouldBeOfType<Failed>().Site.ShouldBe(FailureSite.TrustRecords);
        string line = DiagnosticLine.Render(recorded);
        line.ShouldNotContain(Settings);
        line.ShouldNotContain("Northwind");
        line.ShouldNotContain("me@northwind.example");
    }

    [Fact]
    public async Task LetAnyOtherFailureThrough()
    {
        FakeClaudeTrust claude = new FakeClaudeTrust().Failing(new InvalidOperationException("a bug"));

        await Should.ThrowAsync<InvalidOperationException>(() => new TrustRecords(claude, log).ReadAsync());
    }

    public static TheoryData<Exception> Unreadable() =>
    [
        new IOException($"The process cannot access the file '{Settings}' because it is being used by another process."),
        new UnauthorizedAccessException($"Access to the path '{Settings}' is denied."),
        new InvalidDataException("Claude Code's settings file is not JSON.", new FormatException("'Northwind' me@northwind.example is invalid")),
    ];
}