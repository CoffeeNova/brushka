using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Devices.Application.Accounts;
using Brushka.Devices.Infrastructure.Data;

namespace Brushka.Devices.Infrastructure.Accounts;

internal sealed class AdvisoryDeviceAccountsLock : IDeviceAccountsLock
{
    private readonly DevicesDbContext _database;

    public AdvisoryDeviceAccountsLock(DevicesDbContext database)
    {
        _database = database;
    }

    public Task Acquire(Guid deviceId, CancellationToken cancellationToken) =>
        _database.AcquireTransactionLock(DeviceAccountsLockKey.For(deviceId), cancellationToken);
}
