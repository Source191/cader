namespace Source191.Cader.Application.Views;

/// <summary>Carry out the ticked lines of the tidy-up dialog, in order, judging each again as it comes.</summary>
public sealed record TidyUp(IReadOnlyList<TidyLine.Item> Lines) : ViewEffect;