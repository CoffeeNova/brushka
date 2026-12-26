using Ardalis.Specification;
using Brushka.Devices.Domain.Pairing;

namespace Brushka.Devices.Application.Pairing.StartPairing;

internal sealed class PairingsWithUserCode : Specification<PairingRequest>
{
    public PairingsWithUserCode(UserCode code)
    {
        var value = code.Value;
        Query.Where(pairing => pairing.UserCode == value);
    }
}
