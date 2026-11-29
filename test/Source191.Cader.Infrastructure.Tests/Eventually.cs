namespace Source191.Cader.Infrastructure.Tests;

/// <summary>Waits on the real watcher, whose changes arrive on pool threads a little after the write, without a fixed sleep.</summary>
internal static class Eventually
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(20);

    /// <summary>Done once the condition holds; fails the fact, saying why, if it has not within five seconds.</summary>
    public static async Task UntilAsync(Func<bool> condition, string because)
    {
        DateTimeOffset giveUp = DateTimeOffset.UtcNow + Patience;
        while (!condition())
        {
            DateTimeOffset.UtcNow.ShouldBeLessThan(giveUp, because);
            await Task.Delay(Poll, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Done once nothing more has been heard for the quiet span, or after five seconds, so a late change from one step is not taken for the next's.</summary>
    public static async Task QuietAsync<T>(IReadOnlyCollection<T> heard, TimeSpan quiet)
    {
        int count = heard.Count;
        DateTimeOffset quietSince = DateTimeOffset.UtcNow;
        DateTimeOffset giveUp = quietSince + Patience;
        while (DateTimeOffset.UtcNow - quietSince < quiet && DateTimeOffset.UtcNow < giveUp)
        {
            await Task.Delay(Poll, TestContext.Current.CancellationToken);
            if (heard.Count != count)
            {
                count = heard.Count;
                quietSince = DateTimeOffset.UtcNow;
            }
        }
    }
}