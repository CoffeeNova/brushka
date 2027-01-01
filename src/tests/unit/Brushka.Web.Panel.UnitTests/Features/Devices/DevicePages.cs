using Brushka.Shared.Contracts.Devices;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

internal static class DevicePages
{
    public static DeviceResponse NewDevice(string name, DateTimeOffset? lastSyncAt = null) =>
        new(Guid.NewGuid(), name, "windows", "Windows 11", "0.1.0", DateTimeOffset.UnixEpoch, lastSyncAt);
}
