using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Views;

/// <summary>What was read about a piece of setup.</summary>
public closed record SetupState
{
    /// <summary>Not read yet: the setup is read off the UI thread when the tab is shown.</summary>
    public sealed record Reading : SetupState;

    public sealed record Unreadable : SetupState;

    /// <summary>In place at this path: the settings file, the profiles' fragment, the diagnostic log.</summary>
    public sealed record At(string Path) : SetupState;

    /// <summary>How the running copy was installed, the releases it follows and its folder, and the folders of any other copies.</summary>
    public sealed record ThisCopy(InstallKind Kind, UpdateChannel Channel, FolderPath Program, IReadOnlyList<FolderPath> Others) : SetupState
    {
        public bool Equals(ThisCopy? other) => other is not null && Kind == other.Kind && Channel == other.Channel && Program.Equals(other.Program) && Others.SequenceEqual(other.Others);

        public override int GetHashCode() => HashCode.Combine(Kind, Channel, Program, Others.Count);
    }

    /// <summary>The Claude folder Cader reads, and where its choice came from.</summary>
    public sealed record Folder(ClaudeFolder Claude) : SetupState;

    /// <summary>The diagnostic log's files with the setting on: <c>cader.log</c> and the older <c>cader.log.1</c>, each with its size or absent.</summary>
    public sealed record LogFile(LogFiles Files) : SetupState;

    /// <summary>The diagnostic log's files with the setting off, which may still hold what was written while it was on.</summary>
    public sealed record LogOff(LogFiles Files) : SetupState;

    /// <summary>The older diagnostic log file, <c>cader.log.1</c>, which a rollover left; its row is shown only while it is there.</summary>
    public sealed record OlderLog(LogFiles Files) : SetupState;

    /// <summary>The fragment is at this path, but Windows Terminal hides a Cader profile as deleted.</summary>
    public sealed record HiddenByTerminal(string Path) : SetupState;

    /// <summary>Not set up: the advice is to run <c>cader setup-terminal</c>.</summary>
    public sealed record NotSetUp : SetupState;

    /// <summary>An optional program that was not on the PATH as Cader started.</summary>
    public sealed record NotFound : SetupState;

    /// <summary>Claude's bell is on: its notification channel is the terminal bell.</summary>
    public sealed record Enabled : SetupState;

    /// <summary>Claude notifies through another channel, named as its settings name it.</summary>
    public sealed record OtherChannel(string Channel) : SetupState;

    /// <summary>Switched off: no diagnostic log, or no update check.</summary>
    public sealed record Disabled : SetupState;

    public sealed record Never : SetupState;

    /// <summary>When the console last asked the winget community repository, and the newest release it found or recorded.</summary>
    public sealed record Checked(DateTimeOffset When, NewestRelease Newest) : SetupState;
}