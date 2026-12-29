using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Families.Application.Callers;
using Brushka.Families.Domain.Families;
using Brushka.Families.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Brushka.Families.Infrastructure.Members;

internal sealed class FamilyMemberships : IFamilyMemberships
{
    private readonly FamiliesDbContext _context;

    public FamilyMemberships(FamiliesDbContext context)
    {
        _context = context;
    }

    // The caller is not resolved yet when this runs, so it must see memberships across all families.
    public async Task<IReadOnlyList<Guid>> ListFamilyIdsOfParent(Guid parentId, CancellationToken cancellationToken) =>
        await _context
            .Set<FamilyMember>()
            .AcrossFamilies()
            .AsNoTracking()
            .Where(member => member.ParentId == parentId)
            .Select(member => member.FamilyId)
            .ToListAsync(cancellationToken);
}
