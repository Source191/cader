namespace Source191.Cader.Ports;

/// <summary>Whether a tab's PowerShell runs the user's profile before its script, or starts without it.</summary>
public enum TabProfile
{
    Run,
    Skip,
}
