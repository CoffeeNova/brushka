using Brushka.BuildingBlocks.Application.Data;
using Brushka.Policies.Contracts.Limits;
using Brushka.Policies.Domain.Limits;

namespace Brushka.Policies.Application.Limits;

internal sealed class ChildLimitsReader : IChildLimits
{
    private readonly IReadRepository<ChildPolicy> _policies;

    public ChildLimitsReader(IReadRepository<ChildPolicy> policies)
    {
        _policies = policies;
    }

    public async Task<IReadOnlyList<ChildLimits>> List(
        Guid familyId,
        Guid deviceId,
        IReadOnlyList<Guid> childIds,
        CancellationToken cancellationToken
    )
    {
        var policies = await _policies.List(new PoliciesOfChildren(familyId, childIds), cancellationToken);
        var byChild = policies.ToDictionary(policy => policy.ChildId);
        return
        [
            .. childIds.Select(childId =>
                ToLimits(byChild.GetValueOrDefault(childId) ?? ChildPolicy.Create(familyId, childId), deviceId)
            ),
        ];
    }

    private static ChildLimits ToLimits(ChildPolicy policy, Guid deviceId) =>
        new(
            policy.ChildId,
            policy.Version,
            WeekdayLimitsMapper.ToWeekdays(policy.For(deviceId)),
            WeekdayLimitsMapper.ToWeekdays(policy.Shared)
        );
}
