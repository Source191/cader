using Source191.Cader.Ports;

namespace Source191.Cader.Application.Launch;

/// <summary>A draft looked up by its id: found, or gone because it was used, discarded or forgotten.</summary>
public closed record DraftLookup
{
    public sealed record Found(LaunchDraft Draft) : DraftLookup;

    public sealed record Gone : DraftLookup;
}
