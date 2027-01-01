using Brushka.Shared.Contracts.Devices;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.Features.Devices;

internal union PreviewPairingResult(
    PairingPreviewResponse,
    CodeRefusedError,
    TooManyRequestsError,
    EmailNotConfirmedError,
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
    EmailNotConfirmedError,
    FamilyNotFoundError,
    SessionLostError,
    ServiceUnavailableError
);

internal union ListDevicesResult(DevicesListed, SessionLostError, ServiceUnavailableError);

internal union GetDeviceResult(DeviceResponse, DeviceNotFoundError, SessionLostError, ServiceUnavailableError);

internal union ListAccountsResult(AccountsListed, DeviceNotFoundError, SessionLostError, ServiceUnavailableError);

internal union MapAccountResult(AccountMapped, MappingNotFoundError, SessionLostError, ServiceUnavailableError);

internal sealed record DevicesListed(IReadOnlyList<DeviceResponse> Devices);

internal sealed record AccountsListed(IReadOnlyList<DeviceAccountResponse> Accounts);

internal sealed record AccountMapped;

internal sealed record CodeRefusedError;

internal sealed record NameRefusedError(IReadOnlyList<string> Messages);

internal sealed record PairingUnfinishedError(int RemainingAttempts);

internal sealed record TooManyRequestsError;

internal sealed record EmailNotConfirmedError;

internal sealed record FamilyNotFoundError;

internal sealed record DeviceNotFoundError;

// The device, the account, or the child is gone: the API does not say which.
internal sealed record MappingNotFoundError;
