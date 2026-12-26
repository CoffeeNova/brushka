using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.Devices.Application.Pairing.CompensatePairings;

public sealed record PairingsCompensated;

public sealed record PairingCompensationError(int FailedRows) : IError;

public union PairingCompensationResult(PairingsCompensated, PairingCompensationError);
