internal static class TimeLimit
{
    public static async Task<T> Run<T>(
        TimeSpan limit,
        string timeoutMessage,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken
    )
    {
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        source.CancelAfter(limit);
        try
        {
            return await action(source.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ScriptFailure(timeoutMessage);
        }
    }
}
