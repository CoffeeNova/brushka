using Ardalis.Specification;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Devices.Domain.Accounts;

namespace Brushka.Devices.Application.Accounts;

// Removed accounts included, for the same reason as in MappedAccountsOfDevice.
internal sealed class MappedAccountsOfChild : Specification<DeviceAccount, ChildAccount>
{
    public MappedAccountsOfChild(Guid familyId, Guid childId)
    {
        Query
            .Where(account => account.FamilyId == familyId && account.ChildId == childId)
            .Select(account => new ChildAccount(account.Id, account.DeviceId, account.MappedSince));
    }
}
