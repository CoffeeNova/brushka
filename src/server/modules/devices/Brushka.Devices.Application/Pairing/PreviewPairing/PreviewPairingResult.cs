using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Pairing.Models;

namespace Brushka.Devices.Application.Pairing.PreviewPairing;

public union PreviewPairingResult(PairingPreviewModel, PairingCodeError, NotFoundError);
