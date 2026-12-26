using System.Linq.Expressions;
using Brushka.Devices.Domain.Pairing;

namespace Brushka.Devices.Application.Pairing.CompensatePairings;

internal static class CompensationQueues
{
    public static Expression<Func<PairingRequest, bool>> LapsedClaims(DateTimeOffset now)
    {
        var cutoff = now - PairingRequest.CompletionWindow;
        return pairing =>
            pairing.ConfirmedAt != null
            && pairing.CompletedAt == null
            && pairing.AbandonedAt == null
            && pairing.ConfirmedAt <= cutoff;
    }

    public static Expression<Func<PairingRequest, bool>> IdentitiesToRelease(DateTimeOffset now)
    {
        var cutoff = now - PairingRequest.CompletionWindow;
        return pairing =>
            pairing.AbandonedAt != null && pairing.IdentityReleasedAt == null && pairing.AbandonedAt <= cutoff;
    }
}
