using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Infrastructure.Data;

namespace Brushka.Usage.Infrastructure.Intervals;

internal sealed class AdvisoryUsageLock : IUsageLock
{
    private readonly UsageDbContext _database;

    public AdvisoryUsageLock(UsageDbContext database)
    {
        _database = database;
    }

    public Task Acquire(Guid familyId, CancellationToken cancellationToken) =>
        _database.AcquireTransactionLock($"usage:{familyId:D}", cancellationToken);
}
