using Brushka.Shared.Contracts.Policies;
using Brushka.Web.Panel.Features.Rules;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

public sealed class WeekdaysTests
{
    [Test]
    public void All_StartsWithMonday_WhenRead()
    {
        // Act
        var days = Weekdays.All;

        // Assert
        days.ShouldBe([
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday,
            DayOfWeek.Saturday,
            DayOfWeek.Sunday,
        ]);
    }

    [TestCase("sunday", DayOfWeek.Sunday)]
    [TestCase("SUNDAY", DayOfWeek.Sunday)]
    [TestCase("friday", DayOfWeek.Friday)]
    [TestCase(null, DayOfWeek.Monday)]
    [TestCase("", DayOfWeek.Monday)]
    [TestCase("2", DayOfWeek.Monday)]
    [TestCase("someday", DayOfWeek.Monday)]
    public void Parse_ReturnsDay_WhenTextDiffers(string? text, DayOfWeek expected)
    {
        // Act
        var day = Weekdays.Parse(text);

        // Assert
        day.ShouldBe(expected);
    }

    [Test]
    public void LimitOf_ReturnsLimitOfDay_WhenDaysDiffer()
    {
        // Arrange
        var limits = new WeekdayLimits(1, 2, 3, 4, 5, null, 0);

        // Act
        var values = Weekdays.All.Select(day => Weekdays.LimitOf(limits, day));

        // Assert
        values.ShouldBe([1, 2, 3, 4, 5, null, 0]);
    }
}
