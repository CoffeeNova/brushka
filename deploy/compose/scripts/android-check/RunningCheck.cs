// Holds the lock, so that down cannot remove the check while a command works in it.
internal sealed class RunningCheck : IDisposable
{
    private readonly FileStream _lockFile;

    private RunningCheck(FileStream lockFile, CheckState state)
    {
        _lockFile = lockFile;
        State = state;
    }

    public CheckState State { get; }

    public static async Task<RunningCheck> Open(CheckStore store, PageTool tool, CancellationToken cancellationToken)
    {
        var lockFile = await store.Lock(cancellationToken);
        try
        {
            var state = await store.Require(cancellationToken);
            await tool.RequireRunning(cancellationToken);
            return new RunningCheck(lockFile, state);
        }
        catch
        {
            await lockFile.DisposeAsync();
            throw;
        }
    }

    public void Dispose() => _lockFile.Dispose();
}
