using Brushka.Identity.Contracts.Parents;
using Mediator;

namespace Brushka.Identity.Application.Parents.ListParentProfiles;

public sealed record ListParentProfilesQuery(IReadOnlyCollection<Guid> ParentIds)
    : IQuery<IReadOnlyList<ParentProfileModel>>;
