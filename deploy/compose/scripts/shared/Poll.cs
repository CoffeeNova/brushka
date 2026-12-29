internal static class Poll
{
    // Tries at once, and for the last time after the limit has passed.
    public static async Task<bool> Until(
        TimeSpan limit,
        TimeSpan delay,
        Func<CancellationToken, Task<bool>> attempt,
        CancellationToken cancellationToken
    )
    {
        var deadline = DateTimeOffset.UtcNow + limit;
        while (!await attempt(cancellationToken))
        {
            if (DateTimeOffset.UtcNow > deadline)
                return false;

            await Task.Delay(delay, cancellationToken);
        }

        return true;
    }

    public static async Task<T?> For<T>(
        TimeSpan limit,
        TimeSpan delay,
        Func<CancellationToken, Task<T?>> attempt,
        CancellationToken cancellationToken
    )
        where T : class
    {
        T? found = null;
        await Until(limit, delay, async token => (found = await attempt(token)) is not null, cancellationToken);
        return found;
    }
}
