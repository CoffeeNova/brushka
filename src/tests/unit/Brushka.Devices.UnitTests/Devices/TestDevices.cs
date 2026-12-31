using Brushka.Devices.Domain.Devices;

namespace Brushka.Devices.UnitTests.Devices;

internal static class TestDevices
{
    public static Device Create() =>
        Device
            .Create(Guid.NewGuid(), Guid.NewGuid(), "PC", DevicePlatform.Windows, "Windows", "1.0")
            .Value.ShouldBeOfType<Device>();
}
