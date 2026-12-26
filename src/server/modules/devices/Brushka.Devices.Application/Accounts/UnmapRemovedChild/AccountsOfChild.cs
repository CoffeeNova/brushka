using Ardalis.Specification;
using Brushka.Devices.Domain.Accounts;

namespace Brushka.Devices.Application.Accounts.UnmapRemovedChild;

// Removed accounts included: one that returns must not come back mapped to a child that no longer exists.
internal sealed class AccountsOfChild : Specification<DeviceAccount>
{
    public AccountsOfChild(Guid familyId, Guid childId)
    {
        Query.Where(account => account.FamilyId == familyId && account.ChildId == childId);
    }
}
