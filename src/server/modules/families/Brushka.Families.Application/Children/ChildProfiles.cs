using Brushka.BuildingBlocks.Application.Data;
using Brushka.Families.Contracts.Children;
using Brushka.Families.Domain.Children;

namespace Brushka.Families.Application.Children;

internal sealed class ChildProfiles : IChildProfiles
{
    private readonly IReadRepository<ChildProfile> _children;

    public ChildProfiles(IReadRepository<ChildProfile> children)
    {
        _children = children;
    }

    public Task<bool> Exists(Guid familyId, Guid childId, CancellationToken cancellationToken) =>
        _children.Any(new ChildOfFamily(familyId, childId), cancellationToken);

    public Task<IReadOnlyList<Guid>> ListExisting(
        Guid familyId,
        IReadOnlyList<Guid> childIds,
        CancellationToken cancellationToken
    ) => _children.List(new ChildIdsOfFamily(familyId, childIds), cancellationToken);

    public async Task<Guid?> FindFamily(Guid childId, CancellationToken cancellationToken)
    {
        var child = await _children.GetById(childId, cancellationToken);
        return child?.FamilyId;
    }
}
