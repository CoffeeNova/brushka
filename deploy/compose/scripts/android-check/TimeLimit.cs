internal static class TimeLimit
{
    public static async Task Run(
        TimeSpan limit,
        string timeoutMessage,
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken
    )
    {
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        source.CancelAfter(limit);
        try
        {
            await action(source.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ScriptFailure(timeoutMessage);
        }
    }

    public static async Task<T> Run<T>(
        TimeSpan limit,
        string timeoutMessage,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken
    )
    {
        Task<T>? running = null;
        Func<CancellationToken, Task> start = token => running = action(token);
        await Run(limit, timeoutMessage, start, cancellationToken);
        return await running!;
    }
}
