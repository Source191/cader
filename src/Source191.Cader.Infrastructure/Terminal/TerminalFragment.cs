using Source191.Cader.Ports;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Source191.Cader.Adapters.Terminal;

/// <summary>
/// The console's <see href="https://learn.microsoft.com/windows/terminal/json-fragment-extensions">Windows Terminal JSON
/// fragment</see> at <c>&lt;Fragments root&gt;\Cader\cader.json</c>. Windows Terminal reads every fragment at
/// start-up and adds the profiles in it; this class never opens the user's own settings file. Written as
/// UTF-8 without a byte order mark, as fragments must be.
/// The icon source is the tool's own icon, which a build without one simply lacks.
/// </summary>
public sealed class TerminalFragment(string fragmentsRoot, string iconSource) : ITerminalFragment
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static TerminalFragment ForCurrentUser(string iconSource) => new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows Terminal", "Fragments"), iconSource);

    private string FragmentFolder => Path.Combine(fragmentsRoot, TerminalProfiles.Source);

    public string Location => Path.Combine(FragmentFolder, "cader.json");

    private string IconCopy => Path.Combine(FragmentFolder, "logo.ico");

    public bool Exists => File.Exists(Location);

    public ConsoleProfileProgram ConsoleProgram
    {
        get
        {
            try
            {
                using JsonDocument fragment = JsonDocument.Parse(File.ReadAllText(Location));

                return fragment.RootElement.GetProperty("profiles").EnumerateArray()
                    .Where(profile => profile.TryGetProperty("name", out JsonElement name) && name.ValueEquals(TerminalProfiles.ConsoleProfileName))
                    .Select(profile => profile.TryGetProperty("commandline", out JsonElement command) ? command.GetString() : null)
                    .FirstOrDefault()?.Trim('"') is { Length: > 0 } executable
                    ? new ConsoleProfileProgram.Starts(executable)
                    : new ConsoleProfileProgram.NotKnown();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException)
            {
                return new ConsoleProfileProgram.NotKnown();
            }
        }
    }

    public async Task WriteAsync(TerminalProfiles profiles, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(FragmentFolder);
        bool withIcon = TryCopyIcon();
        JsonObject fragment = new()
        {
            ["profiles"] = new JsonArray(
                Profile(TerminalProfiles.ConsoleProfileName, $"\"{profiles.ConsoleExecutable}\"", profiles.ConsoleSound, withIcon),
                Profile(TerminalProfiles.SessionProfileName, TerminalProfiles.SessionCommandLine, profiles.SessionSound, withIcon)),
        };

        await File.WriteAllTextAsync(Location, fragment.ToJsonString(Options), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);
    }

    /// <summary>Copies the tool's icon beside the fragment, where it survives a tool update; false when the tool carries none.</summary>
    private bool TryCopyIcon()
    {
        if (!File.Exists(iconSource))
        {
            return false;
        }

        File.Copy(iconSource, IconCopy, overwrite: true);

        return true;
    }

    public Task<bool> RemoveAsync(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(FragmentFolder))
        {
            return Task.FromResult(false);
        }

        Directory.Delete(FragmentFolder, recursive: true);

        return Task.FromResult(true);
    }

    private JsonObject Profile(string name, string commandLine, BellSound sound, bool withIcon)
    {
        JsonObject profile = new()
        {
            ["name"] = name,
            ["commandline"] = commandLine,
            // Sound, flash the window, flash the taskbar (https://learn.microsoft.com/windows/terminal/customize-settings/profile-advanced).
            ["bellStyle"] = new JsonArray("audible", "window", "taskbar"),
        };
        // Windows Terminal's own sound is its default, so it is written by leaving bellSound out
        // (https://learn.microsoft.com/windows/terminal/customize-settings/profile-advanced).
        if (sound is BellSound.File file)
        {
            profile["bellSound"] = file.Path;
        }

        if (withIcon)
        {
            profile["icon"] = IconCopy;
        }

        return profile;
    }
}