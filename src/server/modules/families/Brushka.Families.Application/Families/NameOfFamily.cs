using Ardalis.Specification;
using Brushka.Families.Domain.Families;

namespace Brushka.Families.Application.Families;

internal sealed class NameOfFamily : Specification<Family, string>
{
    public NameOfFamily(Guid familyId)
    {
        Query.Where(family => family.Id == familyId).Select(family => family.Name);
    }
}
