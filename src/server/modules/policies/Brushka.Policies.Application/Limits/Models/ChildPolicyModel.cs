using Brushka.Policies.Domain.Limits;
using Brushka.Shared.Policy.Limits;

namespace Brushka.Policies.Application.Limits.Models;

public sealed record ChildPolicyModel(string Tag, DailyLimits Shared, IReadOnlyList<DeviceLimits> Devices)
{
    // Every linked PC is listed, unlimited ones too; a stored limit of another PC stays hidden.
    internal static ChildPolicyModel Of(ChildPolicy policy, IReadOnlyList<Guid> linkedDeviceIds) =>
        new(
            PolicyTag.For(policy.Version, linkedDeviceIds),
            policy.Shared,
            [.. linkedDeviceIds.Select(id => new DeviceLimits(id, policy.For(id)))]
        );
}
