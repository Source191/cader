using Source191.Cader.Domain;

namespace Source191.Cader.Ports;

/// <summary>
/// The descriptions a person gave their sessions, one for each job id, which a session keeps through a stop, a rename, a
/// resume and a move to the background. One that cannot be read is left out.
/// </summary>
public interface ISessionDescriptions
{
    Task<IReadOnlyList<DescribedSession>> ReadDescriptionsAsync();

    /// <summary>Throws <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> when the file system refuses the write.</summary>
    Task WriteDescriptionAsync(DescribedSession described);

    Task ForgetDescriptionAsync(JobId job);
}