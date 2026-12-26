using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Policies.Application.Limits.Models;
using Brushka.Policies.Domain.Limits;
using Brushka.Shared.Policy.Limits;
using Mediator;

namespace Brushka.Policies.Application.Limits.SavePolicy;

public sealed record SavePolicyCommand(
    Guid ChildId,
    IReadOnlyList<string> ExpectedTags,
    DailyLimits Shared,
    IReadOnlyList<DeviceLimits> Devices
) : ICommand<SavePolicyResult>;

public sealed record PolicyChangedError : IError;

public union SavePolicyResult(ChildPolicyModel, ValidationError, NotFoundError, PolicyChangedError);
