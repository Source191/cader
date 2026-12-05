using Source191.Cader.Domain;

namespace Source191.Cader.Application.Diagnostics;

/// <summary>No release notes could be read inside the installed tool, so the update key shows none and the first start of a new version says nothing.</summary>
public sealed record PackagedNotesUnreadable(ToolVersion Running) : DiagnosticEvent;