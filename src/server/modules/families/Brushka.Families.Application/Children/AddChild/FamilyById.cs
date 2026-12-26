using Ardalis.Specification;
using Brushka.Families.Domain.Families;

namespace Brushka.Families.Application.Children.AddChild;

internal sealed class FamilyById : Specification<Family>
{
    public FamilyById(Guid familyId)
    {
        Query.Where(family => family.Id == familyId);
    }
}
