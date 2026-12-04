namespace Source191.Cader.Application.Views;

/// <summary>Where a trust tab sends the person once the prompt is accepted: back to the console to press n, or back to the wizard F7 left open to press F5.</summary>
public enum TrustReturn
{
    NewSession,
    Wizard,
}