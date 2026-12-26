using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Families.Application.Families;
using Brushka.Families.Infrastructure.Data;

namespace Brushka.Families.Infrastructure.Families;

internal sealed class AdvisoryFamilyCreationLock : IFamilyCreationLock
{
    private readonly FamiliesDbContext _context;

    public AdvisoryFamilyCreationLock(FamiliesDbContext context)
    {
        _context = context;
    }

    public Task Acquire(Guid parentId, CancellationToken cancellationToken) =>
        _context.AcquireTransactionLock($"family-creation:{parentId:D}", cancellationToken);
}
