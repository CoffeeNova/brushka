using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Pairing.Models;

namespace Brushka.Devices.Application.Pairing.GetPairingStatus;

public union GetPairingStatusResult(PairingStatusModel, NotFoundError);
