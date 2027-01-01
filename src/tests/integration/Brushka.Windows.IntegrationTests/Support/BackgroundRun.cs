namespace Brushka.Windows.IntegrationTests.Support;

// A task that runs until the test ends. Dispose cancels it and expects it to end by that.
internal sealed class BackgroundRun : IAsyncDisposable
{
    private readonly CancellationTokenSource _stop;

    public BackgroundRun(Func<CancellationToken, Task> run, CancellationToken cancellationToken)
    {
        _stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Running = run(_stop.Token);
    }

    public Task Running { get; }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(() => Running);
        _stop.Dispose();
    }
}
