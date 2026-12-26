using Ardalis.Specification;
using Brushka.Identity.Contracts.Parents;
using Brushka.Identity.Domain.Parents;

namespace Brushka.Identity.Application.Parents.Specifications;

public sealed class ParentProfilesByIds : Specification<Parent, ParentProfileModel>
{
    public ParentProfilesByIds(IReadOnlyCollection<Guid> parentIds)
    {
        ArgumentNullException.ThrowIfNull(parentIds);
        Query.Where(parent => parentIds.Contains(parent.Id));
        Query.Select(parent => new ParentProfileModel(parent.Id, parent.Login, parent.Email));
    }
}
