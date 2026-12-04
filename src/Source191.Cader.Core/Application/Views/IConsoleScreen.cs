namespace Source191.Cader.Application.Views;

/// <summary>A full-screen run of the console, every tab in one application: keys go to the active tab's reducer until <see cref="Quit"/>.</summary>
public interface IConsoleScreen
{
    /// <summary>Runs the console from <paramref name="initial"/>; nothing is shown before it.</summary>
    ConsoleExit Run(ConsoleState initial);
}
