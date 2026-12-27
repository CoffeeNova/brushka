using Brushka.Shared.Contracts.Policies;
using Brushka.Shared.Policy.Limits;

namespace Brushka.Policies.Application.Limits;

// By hand: Mapperly cannot read DailyLimits.For.
public static class WeekdayLimitsMapper
{
    public static WeekdayLimits ToWeekdays(DailyLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        return new WeekdayLimits(
            limits.For(DayOfWeek.Monday),
            limits.For(DayOfWeek.Tuesday),
            limits.For(DayOfWeek.Wednesday),
            limits.For(DayOfWeek.Thursday),
            limits.For(DayOfWeek.Friday),
            limits.For(DayOfWeek.Saturday),
            limits.For(DayOfWeek.Sunday)
        );
    }
}
