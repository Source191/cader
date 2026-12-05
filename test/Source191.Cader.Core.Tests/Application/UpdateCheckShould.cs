using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class UpdateCheckShould
{
    private static readonly ToolVersion Running = new("0.9.0");
    private static readonly ReleaseVersion Current = ReleaseVersions.Version("0.9.0");
    private static readonly ReleaseVersion Newer = ReleaseVersions.Version("0.10.0");
    private const string NewerNotes = "## 0.10.0\n### Added\n- A key that opens the Northwind order (#171)\n";
    private const string PreviewNotes = "## Unreleased\n### Added\n- A key that opens the Northwind order (#171)\n- A filter for suppliers (#180)\n";
    private const string OwnNotes = "## Unreleased\n### Added\n- A key that opens the Northwind order (#171)\n";

    private readonly InMemoryState state = new();
    private readonly FakePackageVersions packages = new(["0.8.0", "0.9.0"]);
    private readonly FakePackagedReleaseNotes packaged = new(OwnNotes);
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly Announcements announcements = new();
    private readonly DiagnosticLog log = new(new FakeTimeProvider(Fixtures.Noon), []);

    [Fact]
    public async Task OfferTheRecordedReleaseAtStart()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-1), new NewestRelease.Found(Newer)));
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        check.Status.ShouldBe(new UpdateStatus.Available(Current, Newer));
        packages.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task OfferAFoundReleaseWhenTheRecordCannotBeWritten()
    {
        packages.Answer = new VersionListing.Listed(["0.9.0", "0.10.0"]);
        state.FailNextUpdateCheckWrite(new IOException("The process cannot access the file because it is being used by another process."));
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        check.Status.ShouldBe(new UpdateStatus.Available(Current, Newer));
        (await state.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Never());
    }

    [Fact]
    public async Task RequestOnceAndRecordTheNewest()
    {
        packages.Answer = new VersionListing.Listed(["0.9.0", "0.10.0", "0.11.0-rc.1"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.Calls.ShouldBe(1);
        packages.LastPackageId.ShouldBe("Source191.Cader");
        check.Status.ShouldBe(new UpdateStatus.Available(Current, Newer));
        (await state.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Checked(Fixtures.Noon, new NewestRelease.Found(Newer)));
    }

    [Fact]
    public async Task RecordACheckThatFoundNoRelease()
    {
        packages.Answer = new VersionListing.Listed(["1.0.0-rc.1"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        check.Status.ShouldBe(new UpdateStatus.UpToDate(Current));
        (await state.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Checked(Fixtures.Noon, new NewestRelease.None()));
    }

    [Fact]
    public async Task NotRequestWithinADay()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-23), new NewestRelease.Found(Current)));
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.Calls.ShouldBe(0);
        check.Status.ShouldBe(new UpdateStatus.UpToDate(Current));
    }

    [Fact]
    public async Task OfferNothingForARecordedNewestThatIsNotAVersion()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-1), new NewestRelease.Unreadable("rubbish")));
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.Calls.ShouldBe(0);
        check.Status.ShouldBe(new UpdateStatus.UpToDate(Current));
    }

    [Fact]
    public async Task RequestAtOnceWhenNeverChecked()
    {
        packages.Answer = new VersionListing.Listed(["0.10.0"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.Calls.ShouldBe(1);
        (await state.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Checked(Fixtures.Noon, new NewestRelease.Found(Newer)));
    }

    [Fact]
    public async Task RecordNothingWhenTheRequestFails()
    {
        UpdateCheckRecord.Checked old = new(Fixtures.Noon.AddDays(-2), new NewestRelease.Found(Newer));
        await state.WriteUpdateCheckAsync(old);
        packages.Answer = new VersionListing.NothingLearned();
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.Calls.ShouldBe(1);
        (await state.ReadUpdateCheckAsync()).ShouldBe(old);
        check.Status.ShouldBe(new UpdateStatus.Available(Current, Newer));
    }

    [Fact]
    public async Task NotRequestForAPrerelease()
    {
        UpdateCheck check = Check(new ToolVersion("0.10.0-local"));

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.Calls.ShouldBe(0);
        check.Status.ShouldBe(new UpdateStatus.Off());
    }

    [Fact]
    public async Task NotRequestWhenTurnedOff()
    {
        UpdateCheck check = Check(Running, enabled: false);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.Calls.ShouldBe(0);
        check.Status.ShouldBe(new UpdateStatus.Off());
    }

    [Fact]
    public void SayUpToDateBeforeTheCheckHasRun()
    {
        Check(Running).Status.ShouldBe(new UpdateStatus.UpToDate(Current));
    }

    [Fact]
    public async Task ReadTheSettingEachTimeItIsAsked()
    {
        packages.Answer = new VersionListing.Listed(["0.10.0"]);
        bool enabled = true;
        UpdateCheck check = new(Running, UpdateChannel.Stable, () => enabled, state, packages, new PackagedNotes(Running, packaged, log), announcements, clock);
        await check.RunAsync(TestContext.Current.CancellationToken);

        enabled = false;

        check.Status.ShouldBe(new UpdateStatus.Off());
    }

    [Fact]
    public async Task RecordTheNotesOfANewerRelease()
    {
        packages.Answer = new VersionListing.Listed(["0.9.0", "0.10.0"]);
        packages.Notes["0.10.0"] = NewerNotes;
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.NotesAskedFor.ShouldBe([Newer]);
        (await state.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Checked(Fixtures.Noon, new NewestRelease.Found(Newer), Notes(NewerNotes)));
        check.Notes.ShouldBe(Notes(NewerNotes));
    }

    [Fact]
    public async Task AskForNoNotesWhenAlreadyNewest()
    {
        packages.Answer = new VersionListing.Listed(["0.8.0", "0.9.0"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.NotesAskedFor.ShouldBeEmpty();
        (await state.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Checked(Fixtures.Noon, new NewestRelease.Found(Current), ReleaseNotes.None));
    }

    [Fact]
    public async Task KeepOfferingTheUpdateWhenItsNotesCannotBeRead()
    {
        packages.Answer = new VersionListing.Listed(["0.10.0"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.NotesAskedFor.ShouldBe([Newer]);
        (await state.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Checked(Fixtures.Noon, new NewestRelease.Found(Newer), ReleaseNotes.None));
        check.Status.ShouldBe(new UpdateStatus.Available(Current, Newer));
        check.Notes.ShouldBe(ReleaseNotes.None);
    }

    [Fact]
    public async Task AskForTheNotesAgainWhenTheRecordHasNone()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddDays(-2), new NewestRelease.Found(Newer)));
        packages.Answer = new VersionListing.Listed(["0.10.0"]);
        packages.Notes["0.10.0"] = NewerNotes;
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.NotesAskedFor.ShouldBe([Newer]);
        (await state.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Checked(Fixtures.Noon, new NewestRelease.Found(Newer), Notes(NewerNotes)));
    }

    [Fact]
    public async Task KeepTheRecordedNotesOfTheSameRelease()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddDays(-2), new NewestRelease.Found(Newer), Notes(NewerNotes)));
        packages.Answer = new VersionListing.Listed(["0.10.0"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.NotesAskedFor.ShouldBeEmpty();
        (await state.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Checked(Fixtures.Noon, new NewestRelease.Found(Newer), Notes(NewerNotes)));
    }

    [Fact]
    public async Task OfferTheRecordedNotesAtStart()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-1), new NewestRelease.Found(Newer), Notes(NewerNotes)));
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        check.Notes.ShouldBe(Notes(NewerNotes));
    }

    [Fact]
    public async Task AnnounceANewlyFoundReleaseOnce()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddDays(-2), new NewestRelease.Found(ReleaseVersions.Version("0.9.5"))));
        packages.Answer = new VersionListing.Listed(["0.9.5", "0.10.0"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        announcements.Take().ShouldBe(new StatusMessage.NewerReleaseFound(Newer));
        announcements.Take().ShouldBe(StatusMessage.None);
    }

    [Fact]
    public async Task AnnounceAReleaseFoundOnTheFirstCheck()
    {
        packages.Answer = new VersionListing.Listed(["0.10.0"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        announcements.Take().ShouldBe(new StatusMessage.NewerReleaseFound(Newer));
    }

    [Fact]
    public async Task NotAnnounceAReleaseAlreadyRecorded()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddDays(-2), new NewestRelease.Found(Newer)));
        packages.Answer = new VersionListing.Listed(["0.10.0"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        announcements.Take().ShouldBe(StatusMessage.None);
    }

    [Fact]
    public async Task NotAnnounceAReleaseRecordedWithinADay()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-1), new NewestRelease.Found(Newer)));
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        announcements.Take().ShouldBe(StatusMessage.None);
    }

    [Fact]
    public async Task NotAnnounceTheRunningVersion()
    {
        packages.Answer = new VersionListing.Listed(["0.9.0"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        announcements.Take().ShouldBe(StatusMessage.None);
    }

    [Fact]
    public async Task NotFindAReleaseWingetDoesNotListYet()
    {
        packages.Answer = new VersionListing.Listed(["0.9.0"]);
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        check.Status.ShouldBe(new UpdateStatus.UpToDate(Current), customMessage: "a GitHub Release whose manifest is not merged is not in the listing, so 0.10.0 is never offered");
    }

    private static ReleaseNotes Notes(string text)
    {
        ReleaseNotes.TryParse(text, out ReleaseNotes? notes).ShouldBeTrue();

        return notes;
    }

    [Fact]
    public async Task FollowPreviewsOnThePreviewChannel()
    {
        packages.Answer = new VersionListing.Listed(["0.22.0-preview.67", "0.21.1"]);
        UpdateCheck check = Check(new ToolVersion("0.22.0-preview.66"), channel: UpdateChannel.Preview);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.Calls.ShouldBe(1);
        check.Status.ShouldBe(new UpdateStatus.Available(ReleaseVersions.Version("0.22.0-preview.66"), ReleaseVersions.Version("0.22.0-preview.67")));
    }

    [Fact]
    public async Task NeverOfferARecordedPrereleaseOnTheStableChannel()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-1), NewestRelease.Recorded("0.10.0-preview.1")));
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        check.Status.ShouldBe(new UpdateStatus.UpToDate(Current));
    }

    [Fact]
    public async Task NeverRequestForALocalBuild()
    {
        UpdateCheck check = Check(new ToolVersion("0.22.0"), channel: UpdateChannel.Local);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packages.Calls.ShouldBe(0);
        check.Status.ShouldBe(new UpdateStatus.LocalBuild());
    }

    [Fact]
    public async Task ReadTheOwnNotesWhenARecordedPreviewIsOffered()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-1), NewestRelease.Recorded("0.22.0-preview.73"), Notes(PreviewNotes)));
        UpdateCheck check = Check(new ToolVersion("0.22.0-preview.72"), channel: UpdateChannel.Preview);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packaged.Reads.ShouldBe(1);
        check.OwnNotes.ShouldBe(Notes(OwnNotes));
    }

    [Fact]
    public async Task ReadTheOwnNotesWhenACheckFindsAPreview()
    {
        packages.Answer = new VersionListing.Listed(["0.22.0-preview.73"]);
        packages.Notes["0.22.0-preview.73"] = PreviewNotes;
        UpdateCheck check = Check(new ToolVersion("0.22.0-preview.72"), channel: UpdateChannel.Preview);

        await check.RunAsync(TestContext.Current.CancellationToken);

        check.Notes.ShouldBe(Notes(PreviewNotes));
        check.OwnNotes.ShouldBe(Notes(OwnNotes));
    }

    [Fact]
    public async Task NotReadTheOwnNotesForAStableOffer()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-1), new NewestRelease.Found(Newer), Notes(NewerNotes)));
        UpdateCheck check = Check(Running);

        await check.RunAsync(TestContext.Current.CancellationToken);

        packaged.Reads.ShouldBe(0);
        check.OwnNotes.ShouldBe(ReleaseNotes.None);
    }

    [Fact]
    public async Task HaveNoOwnNotesWhenTheyCannotBeRead()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-1), NewestRelease.Recorded("0.22.0-preview.73"), Notes(PreviewNotes)));
        UpdateCheck check = new(new ToolVersion("0.22.0-preview.72"), UpdateChannel.Preview, () => true, state, packages, new PackagedNotes(new ToolVersion("0.22.0-preview.72"), new FakePackagedReleaseNotes(), log), announcements, clock);

        await check.RunAsync(TestContext.Current.CancellationToken);

        check.OwnNotes.ShouldBe(ReleaseNotes.None);
    }

    [Fact]
    public async Task AskWhenTheKeyDoesThoughTheDaysCheckIsDone()
    {
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon.AddHours(-20), new NewestRelease.Found(Current)));
        packages.Answer = new VersionListing.Listed(["0.9.0", "0.10.0"]);
        UpdateCheck check = Check(Running);
        await check.RunAsync(TestContext.Current.CancellationToken);
        check.Status.ShouldBe(new UpdateStatus.UpToDate(Current));

        UpdateAnswer answer = await check.AskAsync(TestContext.Current.CancellationToken);

        answer.ShouldBe(new UpdateAnswer.Known(TimeSpan.Zero));
        check.Status.ShouldBe(new UpdateStatus.Available(Current, Newer));
        (await state.ReadUpdateCheckAsync()).ShouldBe(new UpdateCheckRecord.Checked(Fixtures.Noon, new NewestRelease.Found(Newer)));
    }

    [Fact]
    public async Task UseAnAnswerAnotherConsoleRecordedMinutesAgo()
    {
        UpdateCheck check = Check(Running);
        await check.RunAsync(TestContext.Current.CancellationToken);
        await state.WriteUpdateCheckAsync(new UpdateCheckRecord.Checked(Fixtures.Noon, new NewestRelease.Found(Newer)));
        clock.Advance(TimeSpan.FromMinutes(3));

        UpdateAnswer answer = await check.AskAsync(TestContext.Current.CancellationToken);

        answer.ShouldBe(new UpdateAnswer.Known(TimeSpan.FromMinutes(3)));
        packages.Calls.ShouldBe(1);
        check.Status.ShouldBe(new UpdateStatus.Available(Current, Newer));
    }

    [Fact]
    public async Task SayNothingWasLearnedAndKeepTheRecord()
    {
        UpdateCheckRecord.Checked recorded = new(Fixtures.Noon.AddHours(-1), new NewestRelease.Found(Newer));
        await state.WriteUpdateCheckAsync(recorded);
        packages.Answer = new VersionListing.NothingLearned();
        UpdateCheck check = Check(Running);

        (await check.AskAsync(TestContext.Current.CancellationToken)).ShouldBe(new UpdateAnswer.Unreachable());

        check.Status.ShouldBe(new UpdateStatus.Available(Current, Newer));
        (await state.ReadUpdateCheckAsync()).ShouldBe(recorded);
    }

    [Fact]
    public async Task MakeOneRequestForTheKeyAndTheDaysCheckAtOnce()
    {
        TaskCompletionSource held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        packages.BeforeAnswer = held.Task;
        UpdateCheck check = Check(Running);

        Task timed = check.RunAsync(TestContext.Current.CancellationToken);
        Task<UpdateAnswer> asked = check.AskAsync(TestContext.Current.CancellationToken);
        held.SetResult();
        await timed;

        (await asked).ShouldBe(new UpdateAnswer.Known(TimeSpan.Zero));
        packages.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task AskAfterACheckThatFaulted()
    {
        FakePackageVersions broken = new(["0.9.0", "0.10.0"]) { BeforeAnswer = Task.FromException(new InvalidOperationException("broken")) };
        UpdateCheck check = new(Running, UpdateChannel.Stable, () => true, state, broken, new PackagedNotes(Running, packaged, log), announcements, clock);
        await Should.ThrowAsync<InvalidOperationException>(() => check.RunAsync(TestContext.Current.CancellationToken));
        broken.BeforeAnswer = Task.CompletedTask;

        (await check.AskAsync(TestContext.Current.CancellationToken)).ShouldBe(new UpdateAnswer.Known(TimeSpan.Zero));
    }

    [Fact]
    public async Task AnnounceNothingTheKeyFound()
    {
        packages.Answer = new VersionListing.Listed(["0.10.0"]);
        UpdateCheck check = Check(Running);

        await check.AskAsync(TestContext.Current.CancellationToken);
        await check.RunAsync(TestContext.Current.CancellationToken);

        announcements.Take().ShouldBe(StatusMessage.None);
    }

    [Fact]
    public async Task MakeNoRequestForTheKeyWhenOff()
    {
        await Check(Running, enabled: false).AskAsync(TestContext.Current.CancellationToken);

        packages.Calls.ShouldBe(0);
    }

    private UpdateCheck Check(ToolVersion running, bool enabled = true, UpdateChannel channel = UpdateChannel.Stable) => new(running, channel, () => enabled, state, packages, new PackagedNotes(running, packaged, log), announcements, clock);
}