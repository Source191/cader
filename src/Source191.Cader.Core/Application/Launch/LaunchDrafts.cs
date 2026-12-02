using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Launch;

/// <summary>
/// The rules for launch drafts: a launch is saved before it begins, one draft for each folder, replacing the draft the
/// wizard showed; a draft unused for 30 days is forgotten. A draft never stops a launch, so every refusal by the state
/// folder is only logged, with no text from the draft.
/// </summary>
public sealed class LaunchDrafts(ILaunchDrafts drafts, TimeProvider clock, DiagnosticLog log)
{
    private static readonly TimeSpan KeptUnused = TimeSpan.FromDays(30);

    public async Task<SavedDraft> SaveAsync(LaunchPlan plan)
    {
        try
        {
            foreach (LaunchDraft earlier in await drafts.ReadDraftsAsync())
            {
                if (earlier.Folder == plan.Repository.Path || plan.ReplacesDraft == new PriorDraft.Shown(earlier.Id))
                {
                    await drafts.ForgetDraftAsync(earlier.Id);
                }
            }

            DraftId id = DraftId.New();
            await drafts.WriteDraftAsync(plan.Draft(id, clock.GetUtcNow()));

            return new SavedDraft.Saved(id);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            Record(failure);
            return new SavedDraft.NotSaved();
        }
    }

    /// <summary>Newest first, after forgetting those saved more than 30 days ago; none when the folder cannot be read.</summary>
    public async Task<IReadOnlyList<LaunchDraft>> OfferedAsync()
    {
        try
        {
            DateTimeOffset oldest = clock.GetUtcNow() - KeptUnused;
            List<LaunchDraft> kept = [];
            foreach (LaunchDraft draft in await drafts.ReadDraftsAsync())
            {
                await KeepOrForgetAsync(draft, oldest, kept);
            }

            return [.. kept.OrderByDescending(draft => draft.SavedAt)];
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            Record(failure);
            return [];
        }
    }

    /// <summary>The draft with this id, unless it was used, discarded or forgotten.</summary>
    public async Task<DraftLookup> FindAsync(DraftId id)
    {
        foreach (LaunchDraft draft in await OfferedAsync())
        {
            if (draft.Id == id)
            {
                return new DraftLookup.Found(draft);
            }
        }

        return new DraftLookup.Gone();
    }

    public async Task ForgetAsync(DraftId id)
    {
        try
        {
            await drafts.ForgetDraftAsync(id);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            Record(failure);
        }
    }

    private async Task KeepOrForgetAsync(LaunchDraft draft, DateTimeOffset oldest, List<LaunchDraft> kept)
    {
        if (draft.SavedAt < oldest)
        {
            await drafts.ForgetDraftAsync(draft.Id);
            return;
        }

        kept.Add(draft);
    }

    private void Record(Exception failure) => log.Record(new Failed(FailureSite.Effect, CodeName.For(typeof(LaunchDrafts)), ExceptionSummary.From(failure)));
}
