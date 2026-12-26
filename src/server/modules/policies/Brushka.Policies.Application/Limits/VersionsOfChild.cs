using Ardalis.Specification;
using Brushka.Policies.Domain.Limits;

namespace Brushka.Policies.Application.Limits;

internal sealed class VersionsOfChild : Specification<ChildPolicyVersion>
{
    public VersionsOfChild(Guid familyId, Guid childId)
    {
        Query.Where(version => version.FamilyId == familyId && version.ChildId == childId);
    }
}
