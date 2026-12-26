using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Pairing.Models;

namespace Brushka.Devices.Application.Pairing.StartPairing;

public union StartPairingResult(PairingStartedModel, ValidationError, PairingCapacityError);
