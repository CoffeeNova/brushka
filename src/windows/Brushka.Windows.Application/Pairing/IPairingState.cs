using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Application.Pairing;

public interface IPairingState
{
    PairingStatus? Current { get; }

    IAsyncEnumerable<PairingStatus> Watch(CancellationToken cancellationToken);

    void Report(PairingStatus status);

    bool TryReport(PairingStatus? expected, PairingStatus status);

    void RequestStart();
}
