using Brushka.Shared.Contracts.Devices;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.Features.Devices;

internal union PreviewPairingResult(
    PairingPreviewResponse,
    CodeRefusedError,
    TooManyRequestsError,
    FamilyNotFoundError,
    SessionLostError,
    ServiceUnavailableError
);

internal union ConfirmPairingResult(
    DeviceResponse,
    CodeRefusedError,
    NameRefusedError,
    PairingUnfinishedError,
    TooManyRequestsError,
    FamilyNotFoundError,
    SessionLostError,
    ServiceUnavailableError
);

internal sealed record CodeRefusedError;

internal sealed record NameRefusedError(IReadOnlyList<string> Messages);

internal sealed record PairingUnfinishedError(int RemainingAttempts);

internal sealed record TooManyRequestsError;

internal sealed record FamilyNotFoundError;
