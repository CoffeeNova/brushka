using System.Diagnostics;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Identity.Contracts.Devices;
using Brushka.Identity.Domain.Devices;

namespace Brushka.Identity.Application.Devices;

internal sealed class DevicePublicKeys : IDevicePublicKeys
{
    public DevicePublicKeyCheckResult Normalize(string publicKey) =>
        DevicePublicKey.Parse(publicKey) switch
        {
            DevicePublicKey key => new NormalizedDevicePublicKey(key.Pem),
            ValidationError invalid => invalid,
            null => throw new UnreachableException(),
        };
}
