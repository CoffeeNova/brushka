using Ardalis.Specification;
using Brushka.Devices.Domain.Pairing;

namespace Brushka.Devices.Application.Pairing.CompensatePairings;

internal sealed class LapsedClaimsByAge : Specification<PairingRequest, DateTimeOffset?>
{
    public LapsedClaimsByAge(DateTimeOffset now)
    {
        Query.Where(CompensationQueues.LapsedClaims(now)).OrderBy(pairing => pairing.ConfirmedAt);
        Query.Select(pairing => pairing.ConfirmedAt);
    }
}
