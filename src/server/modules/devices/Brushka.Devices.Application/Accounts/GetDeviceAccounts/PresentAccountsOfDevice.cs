using Ardalis.Specification;
using Brushka.Devices.Application.Accounts.Models;
using Brushka.Devices.Domain.Accounts;

namespace Brushka.Devices.Application.Accounts.GetDeviceAccounts;

// PostgreSQL sorts null names last.
internal sealed class PresentAccountsOfDevice : Specification<DeviceAccount, DeviceAccountModel>
{
    public PresentAccountsOfDevice(Guid deviceId)
    {
        Query
            .Where(account => account.DeviceId == deviceId && account.RemovedAt == null)
            .OrderBy(account => account.DisplayName)
            .ThenBy(account => account.Id);
        Query.Select(account => new DeviceAccountModel(
            account.Id,
            account.DisplayName,
            account.IsAdmin,
            account.ChildId
        ));
    }
}
