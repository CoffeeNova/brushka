using Brushka.Shared.Contracts.Policies;

namespace Brushka.Web.Panel.Features.Rules;

internal static class Weekdays
{
    public static IReadOnlyList<DayOfWeek> All { get; } =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday,
    ];

    // By name only: Enum.Parse would also take a number.
    public static DayOfWeek Parse(string? text) =>
        All.FirstOrDefault(day => day.ToString().Equals(text, StringComparison.OrdinalIgnoreCase), DayOfWeek.Monday);

    public static int? LimitOf(WeekdayLimits limits, DayOfWeek day) =>
        day switch
        {
            DayOfWeek.Monday => limits.Monday,
            DayOfWeek.Tuesday => limits.Tuesday,
            DayOfWeek.Wednesday => limits.Wednesday,
            DayOfWeek.Thursday => limits.Thursday,
            DayOfWeek.Friday => limits.Friday,
            DayOfWeek.Saturday => limits.Saturday,
            DayOfWeek.Sunday => limits.Sunday,
            _ => throw new ArgumentOutOfRangeException(nameof(day), day, "Unknown day."),
        };
}
