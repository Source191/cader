namespace Source191.Cader.Application;

/// <summary>Which dialog is open, for the word the console's tab shows beside its name while it is (<see cref="Wording.TabTitleDuring(DialogName)"/>).</summary>
public enum DialogName
{
    Keys,
    NewSession,
    Rename,
    Settings,
    FolderPicker,
    FilePicker,
    DeleteSession,
    DeleteBranch,
    CloseEmpty,
    ForceRemove,
    ForceDeleteBranch,
    OpenSolution,
    WhatsNew,
    Memory,
    ProblemReport,
    ClearLog,
    AccountLabel,
    Description,
    RefreshChange,
    ResetSettings,
    Quit,
    UntrustedStart,
    TidyUp,
}