using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.Features.Family;

internal union CreateFamilyResult(
    FamilyResponse,
    EmailNotConfirmedError,
    FamilyExistsError,
    InvalidInputError,
    SessionLostError,
    ServiceUnavailableError
);

internal union AddChildResult(
    ChildProfileResponse,
    FamilyNotFoundError,
    InvalidInputError,
    SessionLostError,
    ServiceUnavailableError
);

internal union RenameChildResult(
    ChildProfileResponse,
    ChildNotFoundError,
    InvalidInputError,
    SessionLostError,
    ServiceUnavailableError
);

internal union RemoveChildResult(ChildRemoved, SessionLostError, ServiceUnavailableError);

internal union DevicePresenceResult(DevicesFound, NoDevicesYet, SessionLostError, ServiceUnavailableError);

internal sealed record ChildRemoved;

internal sealed record DevicesFound;

internal sealed record NoDevicesYet;

internal sealed record EmailNotConfirmedError;

internal sealed record FamilyExistsError;

internal sealed record FamilyNotFoundError;

internal sealed record ChildNotFoundError;

internal sealed record InvalidInputError(IReadOnlyList<string> Messages);
