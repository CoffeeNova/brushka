namespace Brushka.Windows.Application.Accounting;

internal sealed class AccountingGate : IAccountingGate, IDisposable
{
    private readonly SemaphoreSlim _semaphore = new(1);

    public async Task<IDisposable> Enter(CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken);
        return new Entry(_semaphore);
    }

    public void Dispose() => _semaphore.Dispose();

    private sealed class Entry : IDisposable
    {
        private SemaphoreSlim? _semaphore;

        public Entry(SemaphoreSlim semaphore)
        {
            _semaphore = semaphore;
        }

        // A second call must not let two operations in.
        public void Dispose() => Interlocked.Exchange(ref _semaphore, null)?.Release();
    }
}
