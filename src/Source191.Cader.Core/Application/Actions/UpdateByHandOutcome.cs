using Source191.Cader.Application.Effects;

namespace Source191.Cader.Application.Actions;

/// <summary>
/// This copy cannot update itself (a hand install, or a script install missing its script or PowerShell 7), so no update tab
/// was opened and the console stays; the release page has the zip.
/// </summary>
public sealed record UpdateByHandOutcome(string Newest) : Outcome;