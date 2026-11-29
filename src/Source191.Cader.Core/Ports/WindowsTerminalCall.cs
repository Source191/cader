namespace Source191.Cader.Ports;

/// <summary>A run of wt.exe for a tab's script to make: wt by its full path, and its arguments with every semicolon already escaped for wt.</summary>
public sealed record WindowsTerminalCall(string Executable, IReadOnlyList<string> Arguments);
