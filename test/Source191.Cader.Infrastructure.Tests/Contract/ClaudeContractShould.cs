using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Processes;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Source191.Cader.Infrastructure.Tests.Contract;

/// <summary>
/// The console's own Claude adapters against the installed CLI: what fails here is what the console would get wrong. Each
/// session is started with no prompt, so no model call is made, in this repository (which the nightly workflow
/// trusts), and is stopped and removed by job id, since stop and rm take only ids.
/// </summary>
[Trait("Category", ClaudeContract.Category)]
public sealed class ClaudeContractShould
{
    private static readonly TimeSpan ListingDeadline = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan ExitDeadline = TimeSpan.FromSeconds(60);

    /// <summary>The fields an idle background row carries and the listing's parser reads.</summary>
    private static readonly string[] FieldsItReads = ["pid", "id", "cwd", "kind", "startedAt", "sessionId", "name", "status"];

    private readonly ProcessRunner runner = new(TimeSpan.FromMinutes(1));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReadTheVersion()
    {
        ClaudeCli cli = new(runner, ClaudeContract.Executable());

        ClaudeVersionReport.Printed version = (await cli.VersionAsync(Cancellation)).ShouldBeOfType<ClaudeVersionReport.Printed>();

        ReleaseVersion.TryParse(version.Text, out _).ShouldBeTrue($"claude --version gave \"{version.Text}\"");
    }

    /// <summary>
    /// auth status answers loggedIn, exiting 0 when it is true and 1 when it is false, and when it names an email and an
    /// organisation id the console reads them as a login; no value is printed. On the contract runner it answers logged
    /// out: the workflow signs in through CLAUDE_CODE_OAUTH_TOKEN, which the runner drops from its children with every
    /// CLAUDE_CODE_* variable (InheritedEnvironment). A session's session-owner line is not checked here: a session started
    /// with no prompt writes no transcript before its first message (claude-code.md), and a prompt would make a model call.
    /// </summary>
    [Fact]
    public async Task ReadTheLoginFromAuthStatus()
    {
        string executable = ClaudeContract.Executable();

        ProcessResult raw = await runner.RunAsync(new ProcessRequest(executable, ["auth", "status", "--json"], WorkingFolder.Inherit), Cancellation);
        ClaudeLogin login = await new ClaudeCli(runner, executable).LoginAsync(Cancellation);

        using JsonDocument document = JsonDocument.Parse(raw.StandardOutput);
        JsonElement root = document.RootElement;
        root.GetProperty("loggedIn").ValueKind.ShouldBeOneOf(JsonValueKind.True, JsonValueKind.False);
        raw.ExitCode.ShouldBe(root.GetProperty("loggedIn").ValueKind is JsonValueKind.True ? 0 : 1, "claude auth status --json exits 0 when logged in and 1 when not");
        bool namesAnAccount = root.TryGetProperty("email", out JsonElement email) && email.ValueKind is JsonValueKind.String
            && root.TryGetProperty("orgId", out JsonElement organisation) && organisation.ValueKind is JsonValueKind.String;
        (login is ClaudeLogin.LoggedIn).ShouldBe(namesAnAccount && root.GetProperty("loggedIn").ValueKind is JsonValueKind.True, "the console reads a login exactly when auth status names an email and an organisation id");
    }

    [Fact]
    public async Task ListAStartedBackgroundSessionInAKnownState()
    {
        ClaudeCli cli = new(runner, ClaudeContract.Executable());
        SessionName name = UniqueName("listed");

        string jobId = await StartAsync(cli, name);
        try
        {
            Session session = await ListedAsync(cli, name);

            Session.Background background = session.ShouldBeOfType<Session.Background>();
            background.JobId.Value.ShouldBe(jobId);
            background.State.Kind.ShouldNotBe(DisplayStateKind.Unknown, $"the CLI reported a status or state Cader does not know: {background.State}");
        }
        finally
        {
            await EndAsync(cli, jobId);
        }
    }

    [Fact]
    public async Task GiveTheStartedRowEveryFieldItReads()
    {
        string executable = ClaudeContract.Executable();
        ClaudeCli cli = new(runner, executable);
        SessionName name = UniqueName("fields");

        string jobId = await StartAsync(cli, name);
        try
        {
            string[] present = await FieldsOfSettledRowAsync(executable, name);

            FieldsItReads.Except(present).ShouldBeEmpty($"the row has [{string.Join(", ", present)}]");
        }
        finally
        {
            await EndAsync(cli, jobId);
        }
    }

    /// <summary>The console skips a row whose session id is not letters, digits and hyphens, a letter or digit first; a CLI that changed its ids would hide every row.</summary>
    [Fact]
    public async Task ListOnlySessionIdsInTheAcceptedShape()
    {
        ProcessResult listing = await runner.RunAsync(new ProcessRequest(ClaudeContract.Executable(), ["agents", "--json", "--all"], WorkingFolder.Inherit), Cancellation);
        using JsonDocument rows = JsonDocument.Parse(listing.StandardOutput);

        string[] ids = [.. rows.RootElement.EnumerateArray().Where(row => row.TryGetProperty("sessionId", out _)).Select(row => row.GetProperty("sessionId").GetString() ?? string.Empty)];

        ids.Where(id => !SessionId.TryParse(id, out _)).ShouldBeEmpty("every listed session id must have the shape SessionId accepts");
    }

    [Fact]
    public async Task StartWithAnEightCharacterJobIdAndTheMiddleDotDecodedCorrectly()
    {
        ClaudeCli cli = new(runner, ClaudeContract.Executable());

        StartResult started = await cli.StartBackgroundAsync(FolderPath.From(RepositoryFolder.Root()), UniqueName("encoding"), Cancellation);
        try
        {
            StartResult.Started running = started.ShouldBeOfType<StartResult.Started>(started.Message);
            running.JobId.Value.Length.ShouldBe(8);
            running.Message.ShouldContain("·");
        }
        finally
        {
            if (started is StartResult.Started { JobId: JobId jobId })
            {
                await EndAsync(cli, jobId.Value);
            }
        }
    }

    [Fact]
    public async Task RemoveTheSessionByItsJobId()
    {
        ClaudeCli cli = new(runner, ClaudeContract.Executable());
        SessionName name = UniqueName("removed");
        string jobId = await StartAsync(cli, name);
        bool ended = false;
        try
        {
            await ListedAsync(cli, name);

            await EndAsync(cli, jobId);
            ended = true;

            IReadOnlyList<Session> sessions = (await cli.ListSessionsAsync(Cancellation)).Sessions;
            sessions.ShouldNotContain(session => session.Name == Listed.As(name.Value));
        }
        finally
        {
            // Stop and rm throw for an id that is already gone, so the job is ended here only when the fact did not end it.
            if (!ended)
            {
                await EndAsync(cli, jobId);
            }
        }
    }

    /// <summary>
    /// <c>claude -p</c> with no prompt waits 3 s for its standard input, fails on the missing input without calling the model, so the
    /// fact spends no tokens, and exits 1. On a clean machine it registers at about 7 s and exits at about 8.5 s, before a listing
    /// can see it, so <see cref="HoldOpenSettings"/> gives it a SessionStart hook that sleeps for 20 s, which keeps it listed as an
    /// Agent SDK run is (interactive, no status) from about 4 s to about 26 s. A SessionEnd hook no longer does: from CLI 2.1.346 the
    /// run leaves the listing before its SessionEnd hooks run (issue #480). The exit is awaited for <see cref="ExitDeadline"/> after
    /// the listing, because the hook may run for its whole timeout of 40 s and a developer's own hooks lengthen the run further.
    /// </summary>
    [Fact]
    public async Task ListAPromptlessPrintRunAsAnAutomatedRun()
    {
        string executable = ClaudeContract.Executable();
        ClaudeCli cli = new(runner, executable);
        using Process print = StartPrintRun(executable);
        try
        {
            SessionListing listing = await ListedRunAsync(cli, print.Id);

            listing.Sessions.OfType<Session.Interactive>().Select(session => session.ProcessId).ShouldNotContain(print.Id, "the run is listed as a session too");
            print.StandardInput.Close();
            await print.WaitForExitAsync(Cancellation).WaitAsync(ExitDeadline, Cancellation);
            print.ExitCode.ShouldBe(1, "claude -p with no prompt and no input should fail before calling the model");
        }
        finally
        {
            if (!print.HasExited)
            {
                print.Kill(entireProcessTree: true);
            }
        }
    }

    private static Process StartPrintRun(string executable)
    {
        ProcessStartInfo start = new(executable)
        {
            WorkingDirectory = RepositoryFolder.Root(),
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.ArgumentList.Add("-p");
        start.ArgumentList.Add("--settings");
        start.ArgumentList.Add(HoldOpenSettings());
        foreach (string name in start.Environment.Where(variable => InheritedEnvironment.ShouldDrop(variable.Key, variable.Value ?? string.Empty, _ => string.Empty)).Select(variable => variable.Key).ToList())
        {
            start.Environment.Remove(name);
        }

        return Process.Start(start) ?? throw new ShouldAssertException("claude -p did not start.");
    }

    /// <summary>
    /// The settings for <c>--settings</c>: a SessionStart hook holds the run while it is listed, and since the run has no prompt it
    /// fails on its missing input once the hook ends, so holding it open can never let it reach the model; the timeout stops the CLI
    /// cutting the sleep short.
    /// </summary>
    private static string HoldOpenSettings()
    {
        JsonObject hook = new()
        {
            ["type"] = "command",
            ["command"] = "pwsh -NoProfile -Command Start-Sleep -Seconds 20",
            ["timeout"] = 40,
        };
        JsonObject settings = new()
        {
            ["hooks"] = new JsonObject
            {
                ["SessionStart"] = new JsonArray(new JsonObject { ["hooks"] = new JsonArray(hook) }),
            },
        };

        return settings.ToJsonString();
    }

    /// <summary>The listing once it holds the run; a new process takes a few seconds to register.</summary>
    private static async Task<SessionListing> ListedRunAsync(ClaudeCli cli, int processId)
    {
        DateTimeOffset deadline = TimeProvider.System.GetUtcNow() + ListingDeadline;
        while (TimeProvider.System.GetUtcNow() < deadline)
        {
            SessionListing listing = await cli.ListSessionsAsync(Cancellation);
            if (listing.AutomatedRuns.Any(run => run.ProcessId == processId))
            {
                return listing;
            }

            await Task.Delay(TimeSpan.FromSeconds(1), Cancellation);
        }

        throw new ShouldAssertException($"claude -p (process {processId}) was not listed as an automated run within {ListingDeadline.TotalSeconds} s.");
    }

    private static SessionName UniqueName(string purpose)
    {
        string stamp = TimeProvider.System.GetUtcNow().ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);

        return SessionName.From($"contract-{purpose}-{stamp}");
    }

    private static async Task<string> StartAsync(ClaudeCli cli, SessionName name)
    {
        StartResult started = await cli.StartBackgroundAsync(FolderPath.From(RepositoryFolder.Root()), name, Cancellation);
        return started.ShouldBeOfType<StartResult.Started>(started.Message).JobId.Value;
    }

    /// <summary>
    /// The field names of the started job's row once it has them all, or of its last row at the deadline. A job is listed
    /// first without a pid or status (seen 2026-11-02, CLI 2.1.316, on a runner) and gains them as the supervisor starts it.
    /// </summary>
    private async Task<string[]> FieldsOfSettledRowAsync(string executable, SessionName name)
    {
        DateTimeOffset deadline = TimeProvider.System.GetUtcNow() + ListingDeadline;
        string[] present = [];
        while (TimeProvider.System.GetUtcNow() < deadline)
        {
            ProcessResult listing = await runner.RunAsync(new ProcessRequest(executable, ["agents", "--json", "--all"], WorkingFolder.Inherit), Cancellation);
            using JsonDocument rows = JsonDocument.Parse(listing.StandardOutput);
            JsonElement? row = rows.RootElement.EnumerateArray().Cast<JsonElement?>().FirstOrDefault(element => element!.Value.TryGetProperty("name", out JsonElement value) && value.GetString() == name.Value);
            present = row is JsonElement found ? [.. found.EnumerateObject().Select(property => property.Name)] : [];
            if (!FieldsItReads.Except(present).Any())
            {
                return present;
            }

            await Task.Delay(TimeSpan.FromSeconds(1), Cancellation);
        }

        return present;
    }

    /// <summary>The started session as the listing shows it; the supervisor can take a few seconds to list a new job.</summary>
    private static async Task<Session> ListedAsync(ClaudeCli cli, SessionName name)
    {
        DateTimeOffset deadline = TimeProvider.System.GetUtcNow() + ListingDeadline;
        while (TimeProvider.System.GetUtcNow() < deadline)
        {
            IReadOnlyList<Session> sessions = (await cli.ListSessionsAsync(Cancellation)).Sessions;
            Session? listed = sessions.FirstOrDefault(session => session.Name == Listed.As(name.Value));
            if (listed is not null)
            {
                return listed;
            }

            await Task.Delay(TimeSpan.FromSeconds(1), Cancellation);
        }

        throw new ShouldAssertException($"{name.Value} was not listed by claude agents --json --all within {ListingDeadline.TotalSeconds} s.");
    }

    private static async Task EndAsync(ClaudeCli cli, string jobId)
    {
        await cli.StopAsync(JobId.From(jobId), Cancellation);
        await cli.RemoveAsync(JobId.From(jobId), Cancellation);
    }
}