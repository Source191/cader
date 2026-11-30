using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>i on a session: ask for its description, holding the one it has.</summary>
public sealed record AskForDescription(JobId Job, ListedName Name, OptionalDescription Current) : ViewEffect, IDialogEffect;