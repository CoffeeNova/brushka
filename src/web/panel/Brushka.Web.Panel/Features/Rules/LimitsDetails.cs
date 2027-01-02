using System.Diagnostics;
using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Policies;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.Features.Rules;

internal union LimitsDetails(LoadedLimits, ChildNotFoundError, SessionLostError, ServiceUnavailableError)
{
    public static LimitsDetails Combine(GetPolicyResult policy, ListDevicesResult devices) =>
        policy switch
        {
            PolicyRead read => WithDevices(read, devices),
            ChildNotFoundError gone => gone,
            SessionLostError lost => lost,
            ServiceUnavailableError unavailable => unavailable,
            null => throw new UnreachableException(),
        };

    private static LimitsDetails WithDevices(PolicyRead read, ListDevicesResult devices) =>
        devices switch
        {
            DevicesListed listed => new LoadedLimits(read, Join(read.Policy, listed.Devices)),
            SessionLostError lost => lost,
            ServiceUnavailableError unavailable => unavailable,
            null => throw new UnreachableException(),
        };

    private static IReadOnlyList<LimitedDevice> Join(
        ChildPolicyResponse policy,
        IReadOnlyList<DeviceResponse> devices
    ) =>
        [
            .. devices.Join(
                policy.Devices,
                device => device.Id,
                limits => limits.DeviceId,
                (device, limits) => new LimitedDevice(device, limits.Limits)
            ),
        ];
}

// The devices are those of the child that have a name, in the order of the device list.
internal sealed record LoadedLimits(PolicyRead Read, IReadOnlyList<LimitedDevice> Devices);

internal sealed record LimitedDevice(DeviceResponse Device, WeekdayLimits Limits);
