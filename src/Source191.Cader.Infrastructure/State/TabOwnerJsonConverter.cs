using Source191.Cader.Domain;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Source191.Cader.Adapters.State;

/// <summary>
/// Writes a tab's <see cref="TabOwner"/> as the string tab files have always held: the session id, or the word
/// "console" for the console's own tab. No session id can be that word, since the CLI's ids are GUIDs. A job's tab is
/// "job:" and the job id, which no session id can be either, since a colon is not in a session id's shape; an older
/// version reads such a file as corrupt and skips it.
/// </summary>
public sealed class TabOwnerJsonConverter : JsonConverter<TabOwner>
{
    private const string ConsoleWord = "console";

    private const string JobPrefix = "job:";

    public override TabOwner Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetString() switch
    {
        ConsoleWord => TabOwner.Console,
        string text when text.StartsWith(JobPrefix, StringComparison.Ordinal) && JobId.TryParse(text[JobPrefix.Length..], out JobId? job) => new TabOwner.ForJob(job),
        string text when SessionId.TryParse(text, out SessionId? id) => new TabOwner.ForSession(id),
        _ => throw new JsonException("A tab file has no owner."),
    };

    public override void Write(Utf8JsonWriter writer, TabOwner value, JsonSerializerOptions options) => writer.WriteStringValue(value switch
    {
        TabOwner.ForSession session => session.Id.Value,
        TabOwner.ForJob job => JobPrefix + job.Id.Value,
        TabOwner.ForConsole => ConsoleWord,
        _ => throw new UnreachableException(),
    });
}
