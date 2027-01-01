using Brushka.Shared.Contracts.Policies;

namespace Brushka.Web.Panel.Features.Rules;

internal interface IRulesClient
{
    Task<GetPolicyResult> GetPolicy(Guid childId, CancellationToken cancellationToken);

    Task<SavePolicyResult> SavePolicy(
        Guid childId,
        ChildPolicyRequest policy,
        string tag,
        CancellationToken cancellationToken
    );

    Task<GetStatusResult> GetStatus(Guid childId, CancellationToken cancellationToken);

    Task<ListDevicesResult> ListDevices(Guid familyId, CancellationToken cancellationToken);
}
