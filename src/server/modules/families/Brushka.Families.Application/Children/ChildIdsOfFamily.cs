using Ardalis.Specification;
using Brushka.Families.Domain.Children;

namespace Brushka.Families.Application.Children;

internal sealed class ChildIdsOfFamily : Specification<ChildProfile, Guid>
{
    public ChildIdsOfFamily(Guid familyId, IReadOnlyList<Guid> childIds)
    {
        Query.Where(child => child.FamilyId == familyId && childIds.Contains(child.Id)).Select(child => child.Id);
    }
}
