using Ardalis.Specification;
using Brushka.Devices.Domain.Accounts;

namespace Brushka.Devices.Application.Accounts;

// Removed accounts included.
internal sealed class AccountsOfDevice : Specification<DeviceAccount>
{
    public AccountsOfDevice(Guid deviceId)
    {
        Query.Where(account => account.DeviceId == deviceId);
    }
}
