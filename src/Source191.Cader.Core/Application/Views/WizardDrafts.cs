using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Views;

/// <summary>The launch drafts the wizard can offer, newest first, and which of them it shows.</summary>
public sealed record WizardDrafts(IReadOnlyList<LaunchDraft> Offered, int Shown)
{
    public static WizardDrafts None => new([], 0);

    public DraftLookup Current => Offered.ElementAtOrDefault(Shown) is LaunchDraft draft ? new DraftLookup.Found(draft) : new DraftLookup.Gone();

    /// <summary>The draft a launch started now replaces, so the shown one is not left behind when another folder is chosen.</summary>
    public PriorDraft Prior => Current switch
    {
        DraftLookup.Found found => new PriorDraft.Shown(found.Draft.Id),
        DraftLookup.Gone => new PriorDraft.None(),
    };

    /// <summary>The next draft, round again to the first; with one draft or none, the same.</summary>
    public WizardDrafts Next() => Offered.Count > 1 ? this with { Shown = (Shown + 1) % Offered.Count } : this;

    /// <summary>The drafts without one, showing the draft that followed it, or the first when it was the last.</summary>
    public WizardDrafts Without(DraftId id)
    {
        IReadOnlyList<LaunchDraft> remaining = [.. Offered.Where(draft => draft.Id != id)];

        return new WizardDrafts(remaining, remaining.Count == 0 ? 0 : Shown % remaining.Count);
    }
}