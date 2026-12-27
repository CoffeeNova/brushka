using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.UnitTests.Intervals;

namespace Brushka.Usage.UnitTests.Days;

public sealed class DailyUsageOfAccountsTests
{
    [Test]
    public void IsSatisfiedBy_MatchesAskedAccountsAndDates_WhenDaysDiffer()
    {
        // Arrange
        var date = new DateOnly(2027, 1, 4);
        var interval = TestIntervals.Create(DateTimeOffset.UnixEpoch, 1000);
        var asked = DailyUsage.Create(interval, date);
        var otherAccount = DailyUsage.Create(TestIntervals.Create(DateTimeOffset.UnixEpoch, 1000), date);
        var otherDate = DailyUsage.Create(interval, date.AddDays(1));
        var specification = new DailyUsageOfAccounts([interval.DeviceAccountId], [date]);

        // Act
        var matching = new[] { asked, otherAccount, otherDate }.Where(specification.IsSatisfiedBy);

        // Assert
        matching.ShouldBe([asked]);
    }
}
