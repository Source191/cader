namespace Source191.Cader.Application.Views;

/// <summary>r on a setting, or R for every one: ask, then put it back to its default.</summary>
public sealed record AskToReset(ResetTarget Target) : ViewEffect, IDialogEffect;