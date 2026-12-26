using Brushka.BuildingBlocks.Application.Data;
using Brushka.Identity.Application.Parents.Specifications;
using Brushka.Identity.Contracts.Parents;
using Brushka.Identity.Domain.Parents;
using Mediator;

namespace Brushka.Identity.Application.Parents.ListParentProfiles;

public sealed class ListParentProfilesHandler
    : IQueryHandler<ListParentProfilesQuery, IReadOnlyList<ParentProfileModel>>
{
    private readonly IReadRepository<Parent> _parents;

    public ListParentProfilesHandler(IReadRepository<Parent> parents)
    {
        _parents = parents;
    }

    public async ValueTask<IReadOnlyList<ParentProfileModel>> Handle(
        ListParentProfilesQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.ParentIds.Count == 0)
            return [];

        return await _parents.List(new ParentProfilesByIds(query.ParentIds), cancellationToken);
    }
}
