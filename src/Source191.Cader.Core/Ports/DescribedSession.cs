using Source191.Cader.Domain;

namespace Source191.Cader.Ports;

/// <summary>A session's description as kept, under its job id, and when its session was last known to be listed as it was saved.</summary>
public sealed record DescribedSession(JobId Job, SessionDescription Description, DateTimeOffset LastListed);