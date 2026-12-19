using Source191.Cader.Application.Effects;

namespace Source191.Cader.Application.Actions;

/// <summary>What a tidy-up removed and which ticked lines it kept, in the dialog's order.</summary>
public sealed record TidyUpOutcome(TidyCounts Counts, IReadOnlyList<KeptLine> Kept) : Outcome;