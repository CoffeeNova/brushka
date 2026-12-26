using Brushka.Windows.Application.Agents;

namespace Brushka.Windows.UnitTests.Agents;

internal sealed class FakeAgentProcess : IAgentProcess
{
    private readonly TaskCompletionSource<int> _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _disposal = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Action _onTerminate;
    private volatile bool _ignoresTerminate;
    private volatile bool _isTerminated;

    public FakeAgentProcess(int id, Action onTerminate)
    {
        Id = id;
        _onTerminate = onTerminate;
    }

    public int Id { get; }

    public bool IsTerminated => _isTerminated;

    public bool IsDisposed => _disposal.Task.IsCompleted;

    public void Exit(int exitCode = 0) => _exit.TrySetResult(exitCode);

    public Task WaitForDispose(CancellationToken cancellationToken) =>
        _disposal.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);

    public void IgnoreTerminate() => _ignoresTerminate = true;

    public Task<int> WaitForExit(CancellationToken cancellationToken) => _exit.Task.WaitAsync(cancellationToken);

    public void Terminate()
    {
        _onTerminate();
        _isTerminated = true;
        if (!_ignoresTerminate)
            Exit();
    }

    public void Dispose() => _disposal.TrySetResult();
}
