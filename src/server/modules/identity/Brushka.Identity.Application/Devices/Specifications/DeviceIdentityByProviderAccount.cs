using Ardalis.Specification;
using Brushka.Identity.Application.Devices.Models;
using Brushka.Identity.Application.IdentityProvider;
using Brushka.Identity.Domain.Devices;

namespace Brushka.Identity.Application.Devices.Specifications;

public sealed class DeviceIdentityByProviderAccount : Specification<DeviceIdentity, RegisteredDevice>
{
    public DeviceIdentityByProviderAccount(ProviderAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);
        Query.ByProviderAccount(account);
        Query.Select(device => new RegisteredDevice(device.Id, device.FamilyId, device.Status));
    }
}
