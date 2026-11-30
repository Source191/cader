namespace Source191.Cader.Ports;

/// <summary>
/// The <see href="https://learn.microsoft.com/windows/terminal/json-fragment-extensions">Windows Terminal JSON
/// fragment</see> that carries the console's profiles: a file Windows Terminal reads at start-up, beside the user's own
/// settings file, which writing it never touches. Implemented over System.IO at the boundary and faked in tests.
/// </summary>
public interface ITerminalFragment
{
    /// <summary>The fragment file's full path.</summary>
    string Location { get; }

    bool Exists { get; }

    /// <summary>The program the Cader profile starts, which is another copy's when that copy ran the setup last.</summary>
    ConsoleProfileProgram ConsoleProgram { get; }

    Task WriteAsync(TerminalProfiles profiles, CancellationToken cancellationToken);

    /// <summary>Deletes the console's fragment folder and nothing else; false when there was nothing to delete.</summary>
    Task<bool> RemoveAsync(CancellationToken cancellationToken);
}