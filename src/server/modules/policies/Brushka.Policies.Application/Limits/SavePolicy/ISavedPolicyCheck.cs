using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Policies.Domain.Limits;

namespace Brushka.Policies.Application.Limits.SavePolicy;

public interface ISavedPolicyCheck
{
    Task<SavedPolicyResult> Run(ChildPolicy policy, CancellationToken cancellationToken);
}

public sealed record SavedPolicyKept;

public union SavedPolicyResult(SavedPolicyKept, NotFoundError);
