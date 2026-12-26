using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Policies.Application.Limits.Models;
using Mediator;

namespace Brushka.Policies.Application.Limits.GetPolicy;

public sealed record GetPolicyQuery(Guid ChildId) : IQuery<GetPolicyResult>;

public union GetPolicyResult(ChildPolicyModel, NotFoundError);
