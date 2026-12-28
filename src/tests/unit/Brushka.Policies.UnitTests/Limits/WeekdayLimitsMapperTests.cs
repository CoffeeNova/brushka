using Brushka.Policies.Application.Limits;
using Brushka.Shared.Contracts.Policies;
using Brushka.Shared.Policy.Limits;

namespace Brushka.Policies.UnitTests.Limits;

public sealed class WeekdayLimitsMapperTests
{
    [Test]
    public void ToWeekdays_KeepsEveryDay_WhenDaysDiffer()
    {
        // Arrange
        var limits = DailyLimits.Create(
            monday: 1,
            tuesday: 2,
            wednesday: 3,
            thursday: 4,
            friday: 5,
            saturday: 6,
            sunday: null
        );

        // Act
        var weekdays = WeekdayLimitsMapper.ToWeekdays(limits);

        // Assert
        weekdays.ShouldBe(new WeekdayLimits(1, 2, 3, 4, 5, 6, null));
    }
}
