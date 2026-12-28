using Brushka.Shared.Policy.Days;
using Brushka.Usage.Domain.Days;

namespace Brushka.Usage.UnitTests.Days;

public sealed class DeviceDayUsageTests
{
    private static readonly DateTimeOffset _noon = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private static readonly FamilyDay _day = DayOf(_noon);
    private readonly CountedAccount _account = new(Guid.NewGuid(), Guid.NewGuid(), MappedSince: null);

    [TestCase(3, 180)]
    [TestCase(4, 120)]
    public void Of_CountsOnlyPartOfDay_WhenIntervalCrossesMidnight(int dayOfMonth, long expected)
    {
        // Arrange
        var start = new DateTimeOffset(2027, 1, dayOfMonth, 22, 58, 0, TimeSpan.Zero);

        // Act
        var usage = DeviceDayUsage.Of([_account], [Span(start, 300_000)], _day);

        // Assert
        usage.ShouldBe([new DeviceSeconds(_account.DeviceId, expected)]);
    }

    [Test]
    public void Of_CountsNothing_WhenIntervalIsOfYesterday()
    {
        // Arrange
        var start = new DateTimeOffset(2027, 1, 3, 20, 0, 0, TimeSpan.Zero);

        // Act
        var usage = DeviceDayUsage.Of([_account], [Span(start, 60_000)], _day);

        // Assert
        usage.ShouldBe([new DeviceSeconds(_account.DeviceId, 0)]);
    }

    [Test]
    public void Of_CountsWholeDay_WhenDayHas23Hours()
    {
        // Arrange
        var start = new DateTimeOffset(2027, 3, 28, 21, 59, 30, TimeSpan.Zero);

        // Act
        var usage = DeviceDayUsage.Of([_account], [Span(start, 60_000)], DayOf(start));

        // Assert
        usage.ShouldBe([new DeviceSeconds(_account.DeviceId, 30)]);
    }

    [Test]
    public void Of_SumsAccounts_WhenPcHasTwoOfChild()
    {
        // Arrange
        var second = _account with { AccountId = Guid.NewGuid() };
        UsageSpan[] spans = [Span(_noon, 1600), Span(_noon, 1600) with { AccountId = second.AccountId }];

        // Act
        var usage = DeviceDayUsage.Of([_account, second], spans, _day);

        // Assert
        usage.ShouldBe([new DeviceSeconds(_account.DeviceId, 3)]);
    }

    [Test]
    public void Of_ReturnsZero_WhenPcHasNoUsage()
    {
        // Act
        var usage = DeviceDayUsage.Of([_account], [], _day);

        // Assert
        usage.ShouldBe([new DeviceSeconds(_account.DeviceId, 0)]);
    }

    [Test]
    public void Of_OrdersByDevice_WhenSeveralPcsAreGiven()
    {
        // Arrange
        var deviceIds = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).OrderDescending().ToList();
        var accounts = deviceIds.Select(id => new CountedAccount(Guid.NewGuid(), id, MappedSince: null)).ToList();

        // Act
        var usage = DeviceDayUsage.Of(accounts, [], _day);

        // Assert
        usage.Select(device => device.DeviceId).ShouldBe(deviceIds.Order());
    }

    [Test]
    public void Of_LeavesOutSpan_WhenAccountIsNotGiven()
    {
        // Arrange
        var foreign = Span(_noon, 60_000) with { AccountId = Guid.NewGuid() };

        // Act
        var usage = DeviceDayUsage.Of([_account], [Span(_noon, 1000), foreign], _day);

        // Assert
        usage.ShouldBe([new DeviceSeconds(_account.DeviceId, 1)]);
    }

    [TestCase(0, 1)]
    [TestCase(-1, 0)]
    public void Of_CountsFromMapping_WhenMappedSinceIsSet(int startOffsetMilliseconds, long expected)
    {
        // Arrange
        var account = _account with { MappedSince = _noon.AddTicks(5000) };

        // Act
        var usage = DeviceDayUsage.Of([account], [Span(_noon.AddMilliseconds(startOffsetMilliseconds), 1000)], _day);

        // Assert
        usage.ShouldBe([new DeviceSeconds(_account.DeviceId, expected)]);
    }

    [Test]
    public void Of_CountsAll_WhenMappedSinceIsNull()
    {
        // Act
        var usage = DeviceDayUsage.Of([_account], [Span(_day.Start, 1000), Span(_noon, 1000)], _day);

        // Assert
        usage.ShouldBe([new DeviceSeconds(_account.DeviceId, 2)]);
    }

    private static FamilyDay DayOf(DateTimeOffset now) =>
        FamilyCalendar.Day(now, "Europe/Berlin").Value.ShouldBeOfType<FamilyDay>();

    private UsageSpan Span(DateTimeOffset startedAt, long milliseconds) =>
        new(_account.AccountId, startedAt, milliseconds);
}
