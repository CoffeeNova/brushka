using Ardalis.Specification;
using Brushka.Policies.Domain.Limits;

namespace Brushka.Policies.Application.Limits;

internal sealed class PolicyOfChild : Specification<ChildPolicy>
{
    public PolicyOfChild(Guid familyId, Guid childId)
    {
        Query.Where(policy => policy.FamilyId == familyId && policy.ChildId == childId);
    }
}
