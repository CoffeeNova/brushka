using Brushka.Policies.Domain.Limits;
using Brushka.Shared.Contracts.Policies;
using Brushka.Shared.Policy.Limits;

namespace Brushka.Policies.Api.Limits;

internal static class PolicyRequestMapper
{
    public static DailyLimits ToLimits(WeekdayLimits limits) =>
        DailyLimits.Create(
            monday: limits.Monday,
            tuesday: limits.Tuesday,
            wednesday: limits.Wednesday,
            thursday: limits.Thursday,
            friday: limits.Friday,
            saturday: limits.Saturday,
            sunday: limits.Sunday
        );

    public static DeviceLimits ToDeviceLimits(DeviceLimitsRequest device) =>
        new(device.DeviceId, ToLimits(device.Limits));
}
