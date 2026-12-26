using Brushka.Devices.Application.Devices.Models;
using Brushka.Devices.Domain.Devices;
using Riok.Mapperly.Abstractions;

namespace Brushka.Devices.Application.Devices;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class DeviceMapper
{
    public static partial DeviceModel ToModel(Device device);
}
