namespace Source191.Cader.Application.Views;

/// <summary>What a reset puts back to its default: one setting, the repository roots together, or everything.</summary>
public enum ResetTarget
{
    RepositoryRoots,
    WorktreeRoot,
    OpenFolderWith,
    DefaultBase,
    BeforeBranching,
    DefaultPlace,
    PowerShellProfile,
    SessionsRefresh,
    WorktreesRefresh,
    CheckForUpdates,
    DiagnosticLog,
    Everything,
}