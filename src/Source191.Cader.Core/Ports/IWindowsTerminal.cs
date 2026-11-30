using Source191.Cader.Domain;

namespace Source191.Cader.Ports;

/// <summary>The Windows Terminal operations the console needs: open a tab, say how a tab's script opens the console in a fresh tab, and select one by title.</summary>
public interface IWindowsTerminal
{
    Task OpenTabAsync(TabLaunch launch, CancellationToken cancellationToken);

    /// <summary>
    /// The wt.exe run that opens the console in a fresh tab which sets its own title and colour: the Cader profile while
    /// it starts <paramref name="consoleExecutable"/>, else a plain tab running <paramref name="consoleExecutable"/>. Throws
    /// <see cref="TerminalException"/> when wt.exe is not on the PATH.
    /// </summary>
    WindowsTerminalCall ConsoleTab(string consoleExecutable, FolderPath startingDirectory);

    /// <summary>
    /// Selects the tab titled <paramref name="title"/> in the window given (found by its process id), or in every Windows
    /// Terminal window for <see cref="TerminalWindow.Any"/>. False when no such tab item could be found.
    /// </summary>
    Task<bool> FocusTabAsync(TerminalWindow window, string title, CancellationToken cancellationToken);
}