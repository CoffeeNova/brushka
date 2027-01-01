using Brushka.Devices.Application.Devices.Models;
using Brushka.Shared.Contracts.Devices;
using Riok.Mapperly.Abstractions;

namespace Brushka.Devices.Api.Devices;

[Mapper]
internal static partial class DeviceResponseMapper
{
    public static partial DeviceResponse ToResponse(DeviceModel model);

    [MapNestedProperties(nameof(CurrentDeviceModel.Device))]
    public static partial CurrentDeviceResponse ToResponse(CurrentDeviceModel model);
}
