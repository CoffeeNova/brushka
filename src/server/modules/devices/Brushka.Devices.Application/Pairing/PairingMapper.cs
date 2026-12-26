using Brushka.Devices.Application.Pairing.Models;
using Brushka.Identity.Contracts.Devices;
using Riok.Mapperly.Abstractions;

namespace Brushka.Devices.Application.Pairing;

[Mapper]
internal static partial class PairingMapper
{
    public static partial PairingIdentityModel ToModel(DeviceIdentityModel identity);
}
