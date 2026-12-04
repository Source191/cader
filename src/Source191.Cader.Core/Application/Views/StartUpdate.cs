using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>Update from the running version to the newest release, raised once the question is answered yes: what that does depends on how this copy was installed.</summary>
public sealed record StartUpdate(ReleaseVersion Current, ReleaseVersion Newest) : ViewEffect;
