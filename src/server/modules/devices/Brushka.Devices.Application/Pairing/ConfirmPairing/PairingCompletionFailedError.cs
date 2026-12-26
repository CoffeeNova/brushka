using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.Devices.Application.Pairing.ConfirmPairing;

public sealed record PairingCompletionFailedError(int RemainingAttempts) : IError;
