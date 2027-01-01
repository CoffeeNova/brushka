using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Application.Pairing;

internal sealed class PairingState : IPairingState
{
    private readonly Lock _gate = new();
    private readonly List<Channel<PairingStatus>> _subscribers = [];
    private PairingStatus? _current;

    public PairingStatus? Current
    {
        get
        {
            lock (_gate)
                return _current;
        }
    }

    public async IAsyncEnumerable<PairingStatus> Watch([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var subscriber = Subscribe();
        try
        {
            await foreach (var status in subscriber.Reader.ReadAllAsync(cancellationToken))
                yield return status;
        }
        finally
        {
            Unsubscribe(subscriber);
        }
    }

    public void Report(PairingStatus status)
    {
        lock (_gate)
            Publish(status);
    }

    // By reference: Connected without a name is equal before a reset and after a new pairing, but it is another pairing.
    public bool TryReport(PairingStatus? expected, PairingStatus status)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_current, expected))
                return false;

            Publish(status);
            return true;
        }
    }

    public void RequestStart()
    {
        lock (_gate)
        {
            if (_current is PairingStopped)
                Publish(new PairingPreparing());
        }
    }

    // An equal status still replaces the instance, because it can belong to another pairing.
    private void Publish(PairingStatus status)
    {
        var isEqual = status == _current;
        _current = status;
        if (isEqual)
            return;

        foreach (var subscriber in _subscribers)
            subscriber.Writer.TryWrite(status);
    }

    private Channel<PairingStatus> Subscribe()
    {
        var subscriber = Channel.CreateBounded<PairingStatus>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest }
        );
        lock (_gate)
        {
            _subscribers.Add(subscriber);
            if (_current is not null)
                subscriber.Writer.TryWrite(_current);
        }

        return subscriber;
    }

    private void Unsubscribe(Channel<PairingStatus> subscriber)
    {
        lock (_gate)
            _subscribers.Remove(subscriber);
    }
}
