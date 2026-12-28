using Brushka.Policies.Application.Limits;
using Brushka.Policies.Application.Limits.Models;
using Brushka.Policies.Domain.Limits;
using Brushka.Shared.Contracts.Policies;

namespace Brushka.Policies.Api.Limits;

internal static class PolicyResponseMapper
{
    public static ChildPolicyResponse ToResponse(ChildPolicyModel model) =>
        new(WeekdayLimitsMapper.ToWeekdays(model.Shared), [.. model.Devices.Select(ToResponse)]);

    private static DeviceLimitsResponse ToResponse(DeviceLimits device) =>
        new(device.DeviceId, WeekdayLimitsMapper.ToWeekdays(device.Limits));
}
