using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Application.Pairing;

public interface IPairingState
{
    /// <summary>Null until a status was reported.</summary>
    PairingStatus? Current { get; }

    /// <summary>The current status if there is one, then later changes. Intermediate ones may be skipped.</summary>
    IAsyncEnumerable<PairingStatus> Watch(CancellationToken cancellationToken);

    void Report(PairingStatus status);

    /// <summary>
    /// Reports only while <paramref name="expected"/> is still the current instance (null: nothing was reported), and
    /// tells whether it did. An operation that waits passes the status it began with.
    /// </summary>
    bool TryReport(PairingStatus? expected, PairingStatus status);

    /// <summary>Asks for new codes after they have stopped. Ignored in every other status.</summary>
    void RequestStart();
}
