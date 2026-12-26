using Ardalis.Specification;
using Brushka.Devices.Domain.Pairing;

namespace Brushka.Devices.Application.Pairing.StartPairing;

internal sealed class PendingPairingsAt : Specification<PairingRequest>
{
    public PendingPairingsAt(DateTimeOffset now) =>
        Query.Where(pairing => pairing.ConfirmedAt == null && pairing.ExpiresAt > now);
}
