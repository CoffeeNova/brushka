using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Devices.Models;

namespace Brushka.Devices.Application.Pairing.ConfirmPairing;

public union ConfirmPairingResult(
    DeviceModel,
    PairingCodeError,
    PairingCompletionFailedError,
    ValidationError,
    NotFoundError
);
