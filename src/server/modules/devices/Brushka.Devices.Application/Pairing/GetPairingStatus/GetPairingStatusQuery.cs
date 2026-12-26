using Mediator;

namespace Brushka.Devices.Application.Pairing.GetPairingStatus;

public sealed record GetPairingStatusQuery(Guid PairingId) : IQuery<GetPairingStatusResult>;
