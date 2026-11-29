using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Effects;

/// <summary>
/// This console's process, which the update tab waits for, the folder that tab starts in, how this copy was installed and
/// the channel it follows, the folder its files sit in (a script install's <c>install.ps1</c> among them), and the programs
/// that update it: winget for a winget install, PowerShell 7 for a script install.
/// </summary>
public sealed record OwnProcess(int ProcessId, FolderPath Home, InstallKind Kind, UpdateChannel Channel, FolderPath Program, ProgramLocation Winget, ProgramLocation PowerShell);