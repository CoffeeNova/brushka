using System.Diagnostics;
using Brushka.Shared.Contracts.Devices;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.Features.Devices;

internal union DeviceDetails(LoadedDevice, DeviceNotFoundError, SessionLostError, ServiceUnavailableError)
{
    public static DeviceDetails Combine(GetDeviceResult device, ListAccountsResult accounts) =>
        device switch
        {
            DeviceResponse found => WithAccounts(found, accounts),
            DeviceNotFoundError gone => gone,
            SessionLostError lost => lost,
            ServiceUnavailableError unavailable => unavailable,
            null => throw new UnreachableException(),
        };

    public static DeviceDetails WithAccounts(DeviceResponse device, ListAccountsResult accounts) =>
        accounts switch
        {
            AccountsListed listed => new LoadedDevice(device, listed.Accounts),
            DeviceNotFoundError gone => gone,
            SessionLostError lost => lost,
            ServiceUnavailableError unavailable => unavailable,
            null => throw new UnreachableException(),
        };
}

internal sealed record LoadedDevice(DeviceResponse Device, IReadOnlyList<DeviceAccountResponse> Accounts);
