using Ardalis.Specification;
using Brushka.Families.Domain.Families;

namespace Brushka.Families.Application.Families;

internal sealed class TimeZoneOfFamily : Specification<Family, string>
{
    public TimeZoneOfFamily(Guid familyId)
    {
        Query.Where(family => family.Id == familyId).Select(family => family.TimeZone);
    }
}
