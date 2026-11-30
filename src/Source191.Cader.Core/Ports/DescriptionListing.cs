using Source191.Cader.Domain;

namespace Source191.Cader.Ports;

/// <summary>When a described session was last listed as Cader started, and whether the latest start that listed any session missed it.</summary>
public sealed record DescriptionListing(JobId Job, DateTimeOffset LastListed, bool Missed);