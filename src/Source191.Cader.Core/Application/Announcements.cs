using Source191.Cader.Application.Views;

namespace Source191.Cader.Application;

/// <summary>
/// What the console says, at its next redraw, about something found off the UI thread: a newly found release, or an
/// update made outside Cader. Any thread announces; only the UI thread takes, and taking clears it, so each is said once.
/// </summary>
public sealed class Announcements
{
    private readonly SharedSnapshot<StatusMessage> announcement = new(StatusMessage.None);

    public void Announce(StatusMessage message) => announcement.Replace(message);

    /// <summary>The last announcement, once; <see cref="StatusMessage.None"/> after that.</summary>
    public StatusMessage Take()
    {
        StatusMessage taken = announcement.Value;
        announcement.Replace(StatusMessage.None);

        return taken;
    }
}
