using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Text.Json;

namespace Source191.Cader.Adapters.Claude;

/// <summary>
/// Reads which folders Claude Code trusts from its settings file (<c>.claude.json</c>), streaming the JSON and keeping only the keys
/// under <c>projects</c> whose <c>hasTrustDialogAccepted</c> is true; nothing else in the file, which also holds account details,
/// is kept. The file is opened for reading only, sharing it with Claude Code's own writes. No file, no <c>projects</c> object, or
/// projects none of which carries the flag, answer unknown, so a change in the file's shape marks nothing rather than everything.
/// </summary>
public sealed class ClaudeTrustRecords(string file) : IClaudeTrust
{
    private const int TrustFlagDepth = 3;

    public async Task<WorkspaceTrust> ReadAsync()
    {
        if (!File.Exists(file))
        {
            return new WorkspaceTrust.Unknown();
        }

        byte[] json = await ReadSharedAsync();
        try
        {
            return Trusted(json);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("Claude Code's settings file is not JSON.", exception);
        }
    }

    private async Task<byte[]> ReadSharedAsync()
    {
        await using FileStream stream = new(file, new FileStreamOptions { Mode = FileMode.Open, Access = FileAccess.Read, Share = FileShare.ReadWrite | FileShare.Delete, Options = FileOptions.Asynchronous });
        using MemoryStream copy = new();
        await stream.CopyToAsync(copy);

        return copy.ToArray();
    }

    private static WorkspaceTrust Trusted(byte[] json)
    {
        Utf8JsonReader reader = new(json, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        ProjectWalk walk = new();
        while (reader.Read())
        {
            walk.Step(ref reader);
        }

        return walk.Answer();
    }

    /// <summary>Where the reader is among the file's top-level properties and the projects' own.</summary>
    private sealed class ProjectWalk
    {
        private readonly List<FolderPath> trusted = [];
        private bool inProjects;
        private bool sawProjects;
        private bool sawFlag;
        private string project = string.Empty;

        public void Step(ref Utf8JsonReader reader)
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                return;
            }

            switch (reader.CurrentDepth)
            {
                case 1:
                    inProjects = reader.ValueTextEquals("projects"u8);
                    sawProjects |= inProjects;
                    break;
                case 2 when inProjects:
                    project = reader.GetString() ?? string.Empty;
                    break;
                case TrustFlagDepth when inProjects && reader.ValueTextEquals("hasTrustDialogAccepted"u8):
                    sawFlag = true;
                    Flag(ref reader);
                    break;
                default:
                    break;
            }
        }

        public WorkspaceTrust Answer() => sawProjects && sawFlag ? new WorkspaceTrust.Known(trusted) : new WorkspaceTrust.Unknown();

        private void Flag(ref Utf8JsonReader reader)
        {
            if (reader.Read() && reader.TokenType == JsonTokenType.True && FolderPath.TryParse(project, out FolderPath? folder))
            {
                trusted.Add(folder);
            }
        }
    }
}