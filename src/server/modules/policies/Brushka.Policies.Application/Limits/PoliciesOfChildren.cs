using Ardalis.Specification;
using Brushka.Policies.Domain.Limits;

namespace Brushka.Policies.Application.Limits;

internal sealed class PoliciesOfChildren : Specification<ChildPolicy>
{
    public PoliciesOfChildren(Guid familyId, IReadOnlyList<Guid> childIds)
    {
        Query.Where(policy => policy.FamilyId == familyId && childIds.Contains(policy.ChildId));
    }
}
