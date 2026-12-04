using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>The update the update key offers: from the running version to the newest, what changed between them, and what Update now does.</summary>
public sealed record UpdateOffer(ReleaseVersion Current, ReleaseVersion Newest, ReleaseChanges Changes, UpdateRoute Route);
