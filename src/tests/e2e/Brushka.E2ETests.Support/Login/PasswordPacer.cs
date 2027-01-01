namespace Brushka.E2ETests.Support.Login;

internal sealed class PasswordPacer
{
    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(11);
    private readonly TimeProvider _time;
    private readonly Lock _gate = new();
    private long? _lastStep;

    public PasswordPacer(TimeProvider time)
    {
        _time = time;
    }

    public async Task WaitTurn(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var remaining = RemainingOrRecord();
        while (remaining > TimeSpan.Zero)
        {
            await Task.Delay(remaining, _time, cancellationToken);
            remaining = RemainingOrRecord();
        }
    }

    public void Record()
    {
        lock (_gate)
            _lastStep = _time.GetTimestamp();
    }

    private TimeSpan RemainingOrRecord()
    {
        lock (_gate)
        {
            var now = _time.GetTimestamp();
            var remaining = _lastStep is { } last ? _interval - _time.GetElapsedTime(last, now) : TimeSpan.Zero;
            if (remaining <= TimeSpan.Zero)
                _lastStep = now;
            return remaining;
        }
    }
}
