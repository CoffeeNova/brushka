using Brushka.Shared.Policy.Limits;

namespace Brushka.Policies.UnitTests.Limits;

internal static class TestLimits
{
    public static DailyLimits EveryDay(int minutes) =>
        DailyLimits.Create(minutes, minutes, minutes, minutes, minutes, minutes, minutes);
}
