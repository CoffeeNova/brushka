using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Identity.Application.Devices;
using Brushka.Identity.Infrastructure.Data;

namespace Brushka.Identity.Infrastructure.Devices;

internal sealed class AdvisoryDeviceIdentityLock : IDeviceIdentityLock
{
    private readonly IdentityDbContext _context;

    public AdvisoryDeviceIdentityLock(IdentityDbContext context)
    {
        _context = context;
    }

    public Task Acquire(Guid deviceId, CancellationToken cancellationToken) =>
        _context.AcquireTransactionLock($"device-identity:{deviceId:D}", cancellationToken);
}
