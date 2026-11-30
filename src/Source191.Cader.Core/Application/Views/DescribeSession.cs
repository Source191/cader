using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>Give a session this description, or take away the one it has; the session itself is not touched.</summary>
public sealed record DescribeSession(JobId Job, ListedName Name, OptionalDescription Description) : ViewEffect;