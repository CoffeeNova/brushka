using Brushka.Shared.Contracts.Policies;

namespace Brushka.Web.Panel.Features.Rules;

internal static class PolicyEdit
{
    public static ChildPolicyRequest Apply(
        ChildPolicyResponse policy,
        Guid deviceId,
        IReadOnlySet<DayOfWeek> days,
        int? minutes
    ) =>
        new(
            policy.Shared,
            [
                .. policy.Devices.Select(device => new DeviceLimitsRequest(
                    device.DeviceId,
                    device.DeviceId == deviceId ? Change(device.Limits, days, minutes) : device.Limits
                )),
            ]
        );

    public static bool Has(ChildPolicyResponse policy, Guid deviceId, IReadOnlySet<DayOfWeek> days, int? minutes) =>
        policy.Devices.FirstOrDefault(device => device.DeviceId == deviceId) is { } device
        && days.Count > 0
        && days.All(day => Weekdays.LimitOf(device.Limits, day) == minutes);

    private static WeekdayLimits Change(WeekdayLimits limits, IReadOnlySet<DayOfWeek> days, int? minutes)
    {
        return new WeekdayLimits(
            Monday: LimitOn(DayOfWeek.Monday),
            Tuesday: LimitOn(DayOfWeek.Tuesday),
            Wednesday: LimitOn(DayOfWeek.Wednesday),
            Thursday: LimitOn(DayOfWeek.Thursday),
            Friday: LimitOn(DayOfWeek.Friday),
            Saturday: LimitOn(DayOfWeek.Saturday),
            Sunday: LimitOn(DayOfWeek.Sunday)
        );

        int? LimitOn(DayOfWeek day) => days.Contains(day) ? minutes : Weekdays.LimitOf(limits, day);
    }
}
