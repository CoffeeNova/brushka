using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Infrastructure.Data;

namespace Brushka.Usage.Infrastructure.Intervals;

internal sealed class AdvisoryUsageLock : IUsageLock
{
    private readonly UsageDbContext _context;

    public AdvisoryUsageLock(UsageDbContext context)
    {
        _context = context;
    }

    public Task Acquire(Guid familyId, CancellationToken cancellationToken) =>
        _context.AcquireTransactionLock($"usage:{familyId:D}", cancellationToken);
}
