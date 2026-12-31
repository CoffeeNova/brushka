using Brushka.Shared.Contracts.Devices;

namespace Brushka.Web.Panel.Features.Devices;

internal union AddDeviceStep(EnterCode, CheckDevice, NameDevice, DeviceAdded);

internal sealed record EnterCode;

internal sealed record CheckDevice(PairingPreviewResponse Preview);

internal sealed record NameDevice;

internal sealed record DeviceAdded(string Name);
