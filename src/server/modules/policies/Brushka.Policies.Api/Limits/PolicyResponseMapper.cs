using Brushka.Policies.Application.Limits.Models;
using Brushka.Shared.Contracts.Policies;
using Brushka.Shared.Policy.Limits;

namespace Brushka.Policies.Api.Limits;

// By hand: Mapperly cannot read DailyLimits.For.
internal static class PolicyResponseMapper
{
    public static ChildPolicyResponse ToResponse(ChildPolicyModel model) =>
        new(
            ToWeekdays(model.Shared),
            [.. model.Devices.Select(device => new DeviceLimitsResponse(device.DeviceId, ToWeekdays(device.Limits)))]
        );

    private static WeekdayLimits ToWeekdays(DailyLimits limits) =>
        new(
            limits.For(DayOfWeek.Monday),
            limits.For(DayOfWeek.Tuesday),
            limits.For(DayOfWeek.Wednesday),
            limits.For(DayOfWeek.Thursday),
            limits.For(DayOfWeek.Friday),
            limits.For(DayOfWeek.Saturday),
            limits.For(DayOfWeek.Sunday)
        );
}
