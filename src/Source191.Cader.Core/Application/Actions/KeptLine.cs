namespace Source191.Cader.Application.Actions;

/// <summary>A ticked line the tidy-up kept, by the name the dialog showed, and why.</summary>
public sealed record KeptLine(string Name, KeptBecause Because);