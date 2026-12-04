namespace Source191.Cader.Application.Views;

/// <summary>What Update now does for this install.</summary>
public enum UpdateRoute
{
    /// <summary>A winget or script install updates itself in a tab of its own, and Cader quits once it is open.</summary>
    InTab,

    /// <summary>A copy that cannot update itself opens the newest release's page.</summary>
    ReleasePage,
}
