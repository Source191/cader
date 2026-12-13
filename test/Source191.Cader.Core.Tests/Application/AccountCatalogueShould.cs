using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Application;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class AccountCatalogueShould : IDisposable
{
    private const string Claude = @"C:\Users\me\.local\bin\claude.exe";

    private static readonly OrganisationId Northwind = OrganisationId.From("6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91");
    private static readonly OrganisationId Contoso = OrganisationId.From("0b9d4e2f-7a6c-4f3e-8d1b-5c2a9e7f4b60");
    private static readonly KnownAccount Work = new(Northwind, "me@northwind.example", "Northwind Traders", AccountLabel.From("work"), Renamed: true);
    private static readonly KnownAccount Home = new(Contoso, "me@home.example", "Personal", AccountLabel.From("2"), Renamed: false);

    private readonly FakeProcessRunner processes = new();
    private readonly InMemoryState state = new();
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.Zero));
    private readonly AccountCatalogue catalogue;

    public AccountCatalogueShould()
    {
        catalogue = new AccountCatalogue(new ClaudeCli(processes, Claude), state, clock);
    }

    [Fact]
    public void FindNoAccountForASessionWithNoRecordedOwner()
    {
        catalogue.Find(new SessionOwner.NotRecorded()).ShouldBe(new RowAccount.Unrecorded());
    }

    [Fact]
    public async Task FindAnOwnerNotYetSeenLoggedInAsUnseen()
    {
        await state.WriteAccountsAsync([Work]);
        await catalogue.LoadAsync();

        catalogue.Find(new SessionOwner.Recorded(Contoso)).ShouldBe(new RowAccount.Unseen());
    }

    [Fact]
    public async Task FindARememberedOwnerNotLoggedInNow()
    {
        await state.WriteAccountsAsync([Work]);
        await catalogue.LoadAsync();

        catalogue.Find(new SessionOwner.Recorded(Northwind)).ShouldBe(new RowAccount.Known(Work, LoggedInNow: false));
    }

    [Fact]
    public async Task FindTheOwnerLoggedInNow()
    {
        await state.WriteAccountsAsync([Work]);
        await catalogue.LoadAsync();
        LogIn(Northwind, "me@northwind.example", "Northwind Traders");

        await catalogue.RefreshStaleAsync(anyUnseen: false);

        catalogue.Find(new SessionOwner.Recorded(Northwind)).ShouldBe(new RowAccount.Known(Work, LoggedInNow: true));
    }

    [Fact]
    public async Task RememberTheFirstLoginAsOne()
    {
        LogIn(Northwind, "me@northwind.example", "Northwind Traders");

        await catalogue.RefreshStaleAsync(anyUnseen: false);

        KnownAccount first = new(Northwind, "me@northwind.example", "Northwind Traders", AccountLabel.From("1"), Renamed: false);
        (await state.ReadAccountsAsync()).ShouldBe([first]);
        catalogue.Accounts().ShouldBe([new RowAccount.Known(first, LoggedInNow: true)]);
    }

    [Fact]
    public async Task RememberAnotherLoginUnderTheLowestFreeNumber()
    {
        await state.WriteAccountsAsync([Work]);
        await catalogue.LoadAsync();
        LogIn(Contoso, "me@home.example", "Personal");

        await catalogue.RefreshStaleAsync(anyUnseen: false);

        (await state.ReadAccountsAsync()).ShouldBe([Work, Home with { Label = AccountLabel.From("1") }]);
    }

    [Fact]
    public async Task UpdateAChangedEmailAndKeepTheLabel()
    {
        await state.WriteAccountsAsync([Work]);
        await catalogue.LoadAsync();
        LogIn(Northwind, "orders@northwind.example", "Northwind Traders");

        await catalogue.RefreshStaleAsync(anyUnseen: false);

        (await state.ReadAccountsAsync()).ShouldBe([Work with { Email = "orders@northwind.example" }]);
    }

    [Fact]
    public async Task WriteNothingWhenTheLoginIsAlreadyRemembered()
    {
        await state.WriteAccountsAsync([Work]);
        await catalogue.LoadAsync();
        LogIn(Northwind, "me@northwind.example", "Northwind Traders");

        await catalogue.RefreshStaleAsync(anyUnseen: false);

        state.AccountWrites.ShouldBe(1);
    }

    [Fact]
    public async Task WaitFifteenMinutesAfterAnAnswer()
    {
        LogIn(Northwind, "me@northwind.example", "Northwind Traders");
        await catalogue.RefreshStaleAsync(anyUnseen: false);

        clock.Advance(TimeSpan.FromMinutes(14) + TimeSpan.FromSeconds(59));
        await catalogue.RefreshStaleAsync(anyUnseen: false);
        processes.CapturedRequests.Count.ShouldBe(1);

        clock.Advance(TimeSpan.FromSeconds(1));
        await catalogue.RefreshStaleAsync(anyUnseen: false);
        processes.CapturedRequests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task WaitFifteenMinutesAfterALoggedOutAnswer()
    {
        processes.AnswerAll(new ProcessResult(0, """{"loggedIn":false}""", string.Empty));
        await catalogue.RefreshStaleAsync(anyUnseen: false);

        clock.Advance(TimeSpan.FromMinutes(1));
        await catalogue.RefreshStaleAsync(anyUnseen: false);

        processes.CapturedRequests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task TryAgainAfterAMinuteWhenTheReadFailed()
    {
        processes.AnswerAll(new ProcessResult(1, string.Empty, "error"));
        await catalogue.RefreshStaleAsync(anyUnseen: false);

        clock.Advance(TimeSpan.FromSeconds(59));
        await catalogue.RefreshStaleAsync(anyUnseen: false);
        processes.CapturedRequests.Count.ShouldBe(1);

        clock.Advance(TimeSpan.FromSeconds(1));
        await catalogue.RefreshStaleAsync(anyUnseen: false);
        processes.CapturedRequests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ReadWithinAMinuteWhileAnOwnerIsUnseen()
    {
        LogIn(Northwind, "me@northwind.example", "Northwind Traders");
        await catalogue.RefreshStaleAsync(anyUnseen: true);

        clock.Advance(TimeSpan.FromSeconds(59));
        await catalogue.RefreshStaleAsync(anyUnseen: true);
        processes.CapturedRequests.Count.ShouldBe(1);

        clock.Advance(TimeSpan.FromSeconds(1));
        await catalogue.RefreshStaleAsync(anyUnseen: true);
        processes.CapturedRequests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task RunOneLoginAtATime()
    {
        TaskCompletionSource release = new();
        processes.WhileRunning = _ => release.Task;
        LogIn(Northwind, "me@northwind.example", "Northwind Traders");

        Task first = catalogue.RefreshStaleAsync(anyUnseen: false);
        clock.Advance(TimeSpan.FromMinutes(2));
        Task second = catalogue.RefreshStaleAsync(anyUnseen: false);
        release.SetResult();
        await Task.WhenAll(first, second);

        processes.CapturedRequests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task KnowNoCurrentLoginAfterALogOut()
    {
        await state.WriteAccountsAsync([Work]);
        await catalogue.LoadAsync();
        LogIn(Northwind, "me@northwind.example", "Northwind Traders");
        await catalogue.RefreshStaleAsync(anyUnseen: false);

        processes.AnswerAll(new ProcessResult(0, """{"loggedIn":false}""", string.Empty));
        clock.Advance(TimeSpan.FromMinutes(15));
        await catalogue.RefreshStaleAsync(anyUnseen: false);

        catalogue.Find(new SessionOwner.Recorded(Northwind)).ShouldBe(new RowAccount.Known(Work, LoggedInNow: false));
    }

    [Fact]
    public async Task KnowNoCurrentLoginWhenClaudeCannotBeRun()
    {
        await state.WriteAccountsAsync([Work]);
        await catalogue.LoadAsync();
        processes.AnswerAll(new ProcessResult(1, string.Empty, "error"));

        await catalogue.RefreshStaleAsync(anyUnseen: false);

        catalogue.Accounts().ShouldBe([new RowAccount.Known(Work, LoggedInNow: false)]);
    }

    [Fact]
    public async Task ListTheAccountsInNumberAwareLabelOrder()
    {
        KnownAccount ten = Home with { Organisation = OrganisationId.From("11111111-1111-4111-8111-111111111111"), Label = AccountLabel.From("10") };
        await state.WriteAccountsAsync([ten, Work, Home]);
        await catalogue.LoadAsync();

        catalogue.Accounts().Select(known => known.Account.Label.Value).ShouldBe(["2", "10", "work"]);
    }

    [Fact]
    public async Task RenameAnAccount()
    {
        await state.WriteAccountsAsync([Home]);
        await catalogue.LoadAsync();

        (await catalogue.RenameAsync(Contoso, AccountLabel.From("personal"))).ShouldBeTrue();

        (await state.ReadAccountsAsync()).ShouldBe([Home with { Label = AccountLabel.From("personal"), Renamed = true }]);
        catalogue.Find(new SessionOwner.Recorded(Contoso)).ShouldBe(new RowAccount.Known(Home with { Label = AccountLabel.From("personal"), Renamed = true }, LoggedInNow: false));
    }

    [Fact]
    public async Task WriteNothingForTheSameLabel()
    {
        await state.WriteAccountsAsync([Home]);
        await catalogue.LoadAsync();

        (await catalogue.RenameAsync(Contoso, AccountLabel.From("2"))).ShouldBeFalse();

        state.AccountWrites.ShouldBe(1);
        catalogue.Find(new SessionOwner.Recorded(Contoso)).ShouldBe(new RowAccount.Known(Home, LoggedInNow: false), "the same label is no rename");
    }

    [Fact]
    public async Task RenameOnlyThatAccount()
    {
        await state.WriteAccountsAsync([Work, Home]);
        await catalogue.LoadAsync();

        await catalogue.RenameAsync(Contoso, AccountLabel.From("personal"));

        (await state.ReadAccountsAsync()).ShouldBe([Work, Home with { Label = AccountLabel.From("personal"), Renamed = true }]);
    }

    [Fact]
    public async Task UpdateOnlyTheAccountLoggedIn()
    {
        await state.WriteAccountsAsync([Work, Home]);
        await catalogue.LoadAsync();
        LogIn(Northwind, "orders@northwind.example", "Northwind Traders");

        await catalogue.RefreshStaleAsync(anyUnseen: false);

        (await state.ReadAccountsAsync()).ShouldBe([Work with { Email = "orders@northwind.example" }, Home]);
    }

    [Fact]
    public async Task WriteASecondRenameAfterTheFirst()
    {
        await state.WriteAccountsAsync([Work, Home]);
        await catalogue.LoadAsync();

        await RenameBothWhileTheFirstWriteIsHeld();

        (await state.ReadAccountsAsync()).ShouldBe([Work with { Label = AccountLabel.From("office") }, Home with { Label = AccountLabel.From("personal"), Renamed = true }]);
    }

    [Fact]
    public async Task WriteASecondRenameAfterTheFirstOnceARefreshHasRun()
    {
        await state.WriteAccountsAsync([Work, Home]);
        await catalogue.LoadAsync();
        processes.AnswerAll(new ProcessResult(0, """{"loggedIn":false}""", string.Empty));
        await catalogue.RefreshStaleAsync(anyUnseen: false);

        await RenameBothWhileTheFirstWriteIsHeld();

        (await state.ReadAccountsAsync()).ShouldBe([Work with { Label = AccountLabel.From("office") }, Home with { Label = AccountLabel.From("personal"), Renamed = true }]);
    }

    [Fact]
    public async Task KeepALoginInMemoryWhenItsWriteFails()
    {
        state.HoldNextAccountWrite(Task.FromException(new IOException("The state file is locked.")));
        LogIn(Northwind, "me@northwind.example", "Northwind Traders");

        await catalogue.RefreshStaleAsync(anyUnseen: false);

        catalogue.Accounts().ShouldBe([new RowAccount.Known(new KnownAccount(Northwind, "me@northwind.example", "Northwind Traders", AccountLabel.From("1"), Renamed: false), LoggedInNow: true)]);
        state.AccountWrites.ShouldBe(0);
    }

    [Fact]
    public async Task RenameNothingForAnAccountNotRemembered()
    {
        (await catalogue.RenameAsync(Contoso, AccountLabel.From("personal"))).ShouldBeFalse();

        state.AccountWrites.ShouldBe(0);
    }

    public void Dispose() => catalogue.Dispose();

    private async Task RenameBothWhileTheFirstWriteIsHeld()
    {
        TaskCompletionSource release = new();
        state.HoldNextAccountWrite(release.Task);

        Task first = catalogue.RenameAsync(Northwind, AccountLabel.From("office"));
        Task second = catalogue.RenameAsync(Contoso, AccountLabel.From("personal"));
        release.SetResult();

        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    private void LogIn(OrganisationId organisation, string email, string name)
    {
        processes.AnswerAll(new ProcessResult(0, $$"""{"loggedIn":true,"email":"{{email}}","orgId":"{{organisation.Value}}","orgName":"{{name}}"}""", string.Empty));
    }

    [Fact]
    public async Task KeepARenameInMemoryAndPassOnTheFailureWhenItsWriteFails()
    {
        await state.WriteAccountsAsync([Home]);
        await catalogue.LoadAsync();
        state.HoldNextAccountWrite(Task.FromException(new IOException("the disk is full")));

        await Should.ThrowAsync<IOException>(() => catalogue.RenameAsync(Contoso, AccountLabel.From("personal")));

        (await state.ReadAccountsAsync()).ShouldBe([Home]);
        catalogue.Find(new SessionOwner.Recorded(Contoso)).ShouldBe(new RowAccount.Known(Home with { Label = AccountLabel.From("personal"), Renamed = true }, LoggedInNow: false));
    }
}