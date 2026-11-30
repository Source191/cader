using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>The description box was answered with this text; blank removes the description.</summary>
public sealed record DescriptionConfirmed(JobId Job, ListedName Name, string Text) : ViewInput;