using Source191.Cader.Domain;

namespace Source191.Cader.Ports;

/// <summary>A tab to open: what it shows, where it starts, the PowerShell script it runs, and whether the user's profile runs first.</summary>
public sealed record TabLaunch(string Title, TabColour Colour, FolderPath StartingDirectory, string Script, TabProfile Profile);