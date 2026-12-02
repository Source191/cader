using Source191.Cader.Domain;

namespace Source191.Cader.Ports;

/// <summary>The launch drafts kept until their sessions start, one file each. One that cannot be read is left out.</summary>
public interface ILaunchDrafts
{
    Task<IReadOnlyList<LaunchDraft>> ReadDraftsAsync();

    /// <summary>Throws <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> when the file system refuses the write.</summary>
    Task WriteDraftAsync(LaunchDraft draft);

    /// <summary>Does nothing for a draft that is not kept.</summary>
    Task ForgetDraftAsync(DraftId draft);
}
