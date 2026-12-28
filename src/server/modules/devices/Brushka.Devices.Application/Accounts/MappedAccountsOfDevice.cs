using Ardalis.Specification;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Devices.Domain.Accounts;

namespace Brushka.Devices.Application.Accounts;

// Removed accounts included: one incomplete account report must not change what the PC enforces.
internal sealed class MappedAccountsOfDevice : Specification<DeviceAccount, MappedAccount>
{
    public MappedAccountsOfDevice(Guid deviceId)
    {
        Query
            .Where(account => account.DeviceId == deviceId && account.ChildId != null)
            .Select(account => new MappedAccount(account.Id, account.Sid, account.ChildId!.Value, account.MappedSince));
    }
}
