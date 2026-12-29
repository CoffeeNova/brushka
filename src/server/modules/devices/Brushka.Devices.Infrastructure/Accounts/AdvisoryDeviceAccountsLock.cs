using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Devices.Application.Accounts;
using Brushka.Devices.Infrastructure.Data;

namespace Brushka.Devices.Infrastructure.Accounts;

internal sealed class AdvisoryDeviceAccountsLock : IDeviceAccountsLock
{
    private readonly DevicesDbContext _context;

    public AdvisoryDeviceAccountsLock(DevicesDbContext context)
    {
        _context = context;
    }

    public Task Acquire(Guid deviceId, CancellationToken cancellationToken) =>
        _context.AcquireTransactionLock(DeviceAccountsLockKey.For(deviceId), cancellationToken);
}
