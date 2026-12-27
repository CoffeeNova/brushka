using Brushka.BuildingBlocks.Application.Data;
using Brushka.Families.Contracts.Families;
using Brushka.Families.Domain.Families;

namespace Brushka.Families.Application.Families;

internal sealed class FamilyTimeZones : IFamilyTimeZones
{
    private readonly IReadRepository<Family> _families;

    public FamilyTimeZones(IReadRepository<Family> families)
    {
        _families = families;
    }

    public Task<string?> Find(Guid familyId, CancellationToken cancellationToken) =>
        _families.FirstOrDefault(new TimeZoneOfFamily(familyId), cancellationToken);
}
