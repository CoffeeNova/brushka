using Brushka.Windows.Agent.Threading;

namespace Brushka.Windows.Agent.UnitTests.Threading;

// Runs actions at once, or keeps them while the test holds the UI thread.
internal sealed class ManualDispatcher : IUiDispatcher
{
    private readonly Lock _gate = new();
    private readonly List<Action> _held = [];
    private bool _isHeld;
    private Exception? _failure;

    public void Hold()
    {
        lock (_gate)
            _isHeld = true;
    }

    public void Release()
    {
        lock (_gate)
        {
            _isHeld = false;
            foreach (var action in _held)
                action();

            _held.Clear();
        }
    }

    public void Fail(Exception failure) => _failure = failure;

    public void Post(Action action)
    {
        lock (_gate)
        {
            if (_isHeld)
                _held.Add(action);
            else
                action();
        }
    }

    public Task Run(Action action, CancellationToken cancellationToken)
    {
        if (_failure is not null)
            return Task.FromException(_failure);

        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Post(() =>
        {
            action();
            done.SetResult();
        });
        return done.Task.WaitAsync(cancellationToken);
    }
}
