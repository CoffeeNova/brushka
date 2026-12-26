using Ardalis.Specification;
using Brushka.Devices.Domain.Pairing;

namespace Brushka.Devices.Application.Pairing.CompensatePairings;

internal sealed class AbandonedPairingsByAge : Specification<PairingRequest, DateTimeOffset?>
{
    public AbandonedPairingsByAge(DateTimeOffset now)
    {
        Query.Where(CompensationQueues.IdentitiesToRelease(now)).OrderBy(pairing => pairing.AbandonedAt);
        Query.Select(pairing => pairing.AbandonedAt);
    }
}
