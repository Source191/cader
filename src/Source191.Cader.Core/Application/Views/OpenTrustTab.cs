using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>Open a Claude Code tab in a folder Claude Code does not trust yet, for its trust prompt; raised by the dialog an untrusted start shows and by F7 in the wizard.</summary>
public sealed record OpenTrustTab(FolderPath Folder, TrustReturn Return) : ViewEffect;