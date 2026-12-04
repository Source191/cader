using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>Open a Claude Code tab in a folder Claude Code does not trust yet, for its trust prompt; raised by the dialog an untrusted start shows.</summary>
public sealed record OpenTrustTab(FolderPath Folder) : ViewEffect;