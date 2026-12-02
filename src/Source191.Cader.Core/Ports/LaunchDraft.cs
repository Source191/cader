using Source191.Cader.Domain;

namespace Source191.Cader.Ports;

/// <summary>
/// What the wizard held when Start was pressed, kept until the session has started: the folder chosen, the directory the
/// session starts in, the name, description and opening prompt as typed (blank for none), the choices, and when it was saved.
/// The texts stay as typed because they go back into the wizard's fields and are checked again on every use.
/// </summary>
public sealed record LaunchDraft(
    DraftId Id,
    FolderPath Folder,
    FolderPath Directory,
    string Name,
    string Description,
    string Prompt,
    LaunchMode Mode,
    WorktreeBase Base,
    BeforeBranching BeforeBranching,
    DateTimeOffset SavedAt);
