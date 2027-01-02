using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Policies;
using Brushka.Shared.Contracts.Usage;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.Features.Rules;

internal union GetPolicyResult(PolicyRead, ChildNotFoundError, SessionLostError, ServiceUnavailableError);

internal union SavePolicyResult(
    PolicySaved,
    PolicyChangedError,
    InvalidInputError,
    ChildNotFoundError,
    SessionLostError,
    ServiceUnavailableError
);

internal union GetStatusResult(ChildStatusResponse, ChildNotFoundError, SessionLostError, ServiceUnavailableError);

internal union ListDevicesResult(DevicesListed, SessionLostError, ServiceUnavailableError);

internal sealed record PolicyRead(ChildPolicyResponse Policy, string Tag);

internal sealed record PolicySaved;

internal sealed record DevicesListed(IReadOnlyList<DeviceResponse> Devices);

internal sealed record PolicyChangedError;

internal sealed record ChildNotFoundError;

internal sealed record InvalidInputError(IReadOnlyList<string> Messages);
