using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Application.Pairing;

internal sealed class PairingState : IPairingState
{
    private readonly Lock _gate = new();
    private readonly ILatestValueBroadcaster<PairingStatus> _changes;
    private PairingStatus? _current;

    public PairingState(ILatestValueBroadcaster<PairingStatus> changes)
    {
        _changes = changes;
    }

    public PairingStatus? Current
    {
        get
        {
            lock (_gate)
                return _current;
        }
    }

    public IAsyncEnumerable<PairingStatus> Watch(CancellationToken cancellationToken) =>
        _changes.Watch(cancellationToken);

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
        _current = status;
        _changes.Publish(status);
    }
}
